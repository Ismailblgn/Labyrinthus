// WebGL'de yazılan dosyalar önce bellekte kalıyor; sayfa yenilenince kaybolmasınlar diye IndexedDB'ye aktarılıyor.
// ModelStorage her yazma ve silmeden sonra çağırıyor (Prototipten Öğrenilenler, bölüm 12).
mergeInto(LibraryManager.library, {
  Labyrinthus_SyncFs: function () {
    FS.syncfs(false, function (err) {
      if (err) console.error("Labyrinthus: kayıt IndexedDB'ye yazılamadı", err);
    });
  }
});
