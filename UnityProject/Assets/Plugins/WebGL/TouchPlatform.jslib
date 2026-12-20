mergeInto(LibraryManager.library, {
  Eldoria_IsTouchDevice: function () {
    var touchPoints = navigator.maxTouchPoints || 0;
    var hasTouchPoints = touchPoints > 0;
    var coarsePointer = window.matchMedia && window.matchMedia('(pointer: coarse)').matches;
    var userAgent = navigator.userAgent || '';
    var mobileBrowser = /Android|iPhone|iPad|iPod|Mobile/i.test(userAgent) ||
      (/Macintosh/i.test(userAgent) && touchPoints > 1);
    return mobileBrowser && (hasTouchPoints || coarsePointer) ? 1 : 0;
  }
});
