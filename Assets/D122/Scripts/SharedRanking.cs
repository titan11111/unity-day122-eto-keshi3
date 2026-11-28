using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Authentication;
using Unity.Services.Leaderboards;

namespace D122
{
    // 名前は表示・保存せず、クラウド上の各プレイヤー最高点から上位3件だけを表示する。
    public sealed class SharedRanking : MonoBehaviour
    {
        public const string BoardId = "eto3_cleared_all_time";
        const string PendingKey = "tg.122.rank.cleared.pending", BestKey = "tg.122.rank.cleared.best", CacheKey = "tg.122.rank.cleared.cache";
        [Serializable] class Cache { public int[] scores; }
        public int[] Scores { get; private set; } = Array.Empty<int>();
        public string Status { get; private set; } = "読み込み中…";
        public bool IsBusy { get; private set; }
        public bool AutoRefresh {get;set;}=true;
        public bool HasPending => PlayerPrefs.HasKey(PendingKey);
        public Action Changed;
        public Action<string> Notice;
        bool repeat, noticesChecked;
        Task authTask;
        float retryAt=30;
        void Update() { if((HasPending || AutoRefresh) && !IsBusy && Time.unscaledTime>=retryAt) {retryAt=Time.unscaledTime+30;Refresh();} }
        void OnApplicationFocus(bool focus) {if(focus && (HasPending || AutoRefresh)) Refresh();}

        void Awake()
        {
            try { var cache=JsonUtility.FromJson<Cache>(PlayerPrefs.GetString(CacheKey,"{}"));
                if(cache?.scores!=null) Scores=cache.scores.Where(s=>s>=0).Take(3).ToArray(); }
            catch { Scores=Array.Empty<int>(); }
            if(Scores.Length>0) Status="前回取得した上位3位";
        }
        public void Refresh() { _ = SynchronizeAsync(); }
        public void Submit(int score) { RememberCount(score); Refresh(); }
        // 古い点数のpending/cacheは一切読まない。端末に残る実際の最高枚数だけを復元。
        void RecoverSavedBest(){int count=PlayerPrefs.GetInt("tg.122.best",0);if(count>0)RememberCount(count);}
        void RememberCount(int score)
        {
            if(score<0) return;
            int best=PlayerPrefs.GetInt(BestKey,-1);
            if(score>best)
            {
                PlayerPrefs.SetInt(BestKey,score);
                PlayerPrefs.SetInt(PendingKey,Math.Max(score,PlayerPrefs.GetInt(PendingKey,-1)));
                PlayerPrefs.Save();
            }
        }
        async Task Authenticate()
        {
            if(UnityServices.State!=ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync(new InitializationOptions().SetEnvironmentName("production"));
            if(!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        static async Task Deadline(Task task)
        {
            if(await Task.WhenAny(task,Task.Delay(15000))!=task)
            {
                _ = task.ContinueWith(t=>{var ignored=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
                throw new TimeoutException();
            }
            await task;
        }
        public async Task SynchronizeAsync()
        {
#if !UNITY_EDITOR
            RecoverSavedBest();
#endif
            if(IsBusy) { repeat=true;return; }
            IsBusy=true; Status=HasPending?"枚数を登録中…":Scores.Length>0?"前回の記録を表示・更新中…":"読み込み中…"; Changed?.Invoke();
            bool success=false;
            try
            {
                if(string.IsNullOrEmpty(Application.cloudProjectId)) throw new InvalidOperationException("Cloud project not linked");
                if(authTask==null || authTask.IsFaulted || authTask.IsCanceled || (authTask.IsCompleted && UnityServices.State==ServicesInitializationState.Initialized && !AuthenticationService.Instance.IsSignedIn)) authTask=Authenticate();
                await Deadline(authTask);
                if(!this) return;
                if(!noticesChecked)
                {
                    noticesChecked=true;
                    try
                    {
                        var task=AuthenticationService.Instance.GetNotificationsAsync();await Deadline(task);
                        if(this && task.Result.Count>0) Notice?.Invoke(string.Join("\n\n",task.Result.Select(n=>n.Message)));
                    }
                    catch { /* 通知の一時障害はランキングの取得を妨げない */ }
                }
                if(HasPending)
                {
                    int sent=PlayerPrefs.GetInt(PendingKey);
                    await Deadline(LeaderboardsService.Instance.AddPlayerScoreAsync(BoardId,sent));
                    if(!this) return;
                    if(PlayerPrefs.GetInt(PendingKey,-1)<=sent) PlayerPrefs.DeleteKey(PendingKey);
                    PlayerPrefs.Save();
                }
                var request=LeaderboardsService.Instance.GetScoresAsync(BoardId,new GetScoresOptions{Offset=0,Limit=3});
                await Deadline(request);if(!this)return;
                Scores=request.Result.Results.OrderBy(e=>e.Rank).Take(3)
                    .Where(e=>!double.IsNaN(e.Score)&&!double.IsInfinity(e.Score)&&e.Score>=0&&e.Score<=int.MaxValue)
                    .Select(e=>(int)Math.Round(e.Score)).ToArray();
                PlayerPrefs.SetString(CacheKey,JsonUtility.ToJson(new Cache{scores=Scores}));PlayerPrefs.Save();
                Status=Scores.Length==0?"接続済み・終了時に枚数を登録":"接続済み・枚数順・30秒ごと更新";
                success=true;
            }
            catch(Exception e)
            {
                if(!this)return;
                Status=HasPending?"接続待ち・枚数はあとで登録します":Scores.Length>0?"前回の記録です。更新で再接続":"接続できません。更新で再試行";
                Debug.LogWarning("[D122] Ranking pending: "+e.GetType().Name+(e is RequestFailedException r?" code="+r.ErrorCode:""));
            }
            finally
            {
                IsBusy=false; retryAt=Time.unscaledTime+30;
                if(this)
                {
                    Changed?.Invoke();bool again=repeat;repeat=false;
                    if(success && (again||HasPending)) Refresh();
                }
            }
        }
    }
}
