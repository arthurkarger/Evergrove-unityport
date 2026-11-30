mergeInto(LibraryManager.library, {
  EvergroveTouchDevice: function () {
    var n = navigator;
    var coarse = typeof window.matchMedia === 'function' && window.matchMedia('(pointer: coarse)').matches;
    var mobile = /Android|iPhone|iPad|iPod|Mobile/i.test(n.userAgent || '');
    var ipad = n.platform === 'MacIntel' && n.maxTouchPoints > 1;
    return (mobile || ipad || (coarse && n.maxTouchPoints > 0)) ? 1 : 0;
  }
});
