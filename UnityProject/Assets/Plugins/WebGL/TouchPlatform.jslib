mergeInto(LibraryManager.library, {
  Eldoria_IsTouchDevice: function () {
    var hasTouchPoints = navigator.maxTouchPoints && navigator.maxTouchPoints > 0;
    var hasTouchEvent = 'ontouchstart' in window;
    var coarsePointer = window.matchMedia && window.matchMedia('(pointer: coarse)').matches;
    return hasTouchPoints || hasTouchEvent || coarsePointer ? 1 : 0;
  }
});
