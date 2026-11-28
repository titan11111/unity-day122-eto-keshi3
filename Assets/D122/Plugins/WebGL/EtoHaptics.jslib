mergeInto(LibraryManager.library, { EtoPulse: function(ms) {
 try { if(!document.hidden && navigator.vibrate) navigator.vibrate(Math.min(20,Math.max(0,ms))); } catch(e) {}
} });
