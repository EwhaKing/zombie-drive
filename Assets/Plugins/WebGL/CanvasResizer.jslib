mergeInto(LibraryManager.library, {
  SetCanvasSize: function (width, height) {
    var canvas = Module.canvas || document.querySelector("#unity-canvas");
    if (!canvas) return;
    canvas.style.width = width + "px";
    canvas.style.height = height + "px";
  }
});