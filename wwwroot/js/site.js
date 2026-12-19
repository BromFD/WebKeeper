// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
(function () {
  // 1. Поиск по списку сайтов (без запросов к серверу)
  var filter = document.getElementById('filter');
  if (filter) {
    filter.addEventListener('input', function () {
      var q = filter.value.trim().toLowerCase();
      var shown = 0;
      document.querySelectorAll('.row').forEach(function (row) {
        var hit = row.dataset.name.indexOf(q) !== -1;
        row.hidden = !hit;
        if (hit) shown++;
      });
      var none = document.getElementById('no-match');
      if (none) none.hidden = shown !== 0;
    });
  }

  // 2. Кнопка в форме меняет текст и блокируется после отправки
  document.querySelectorAll('form[data-busy-form]').forEach(function (form) {
    form.addEventListener('submit', function () {
      var btn = form.querySelector('button[type=submit]');
      if (!btn) return;
      btn.dataset.label = btn.textContent;
      btn.textContent = btn.dataset.busy || 'Отправляем…';
      setTimeout(function () { btn.disabled = true; }, 0);
    });
  });

  // 3. Возврат кнопкой «Назад» не оставляет кнопку заблокированной
  window.addEventListener('pageshow', function (e) {
    if (!e.persisted) return;
    document.querySelectorAll('form[data-busy-form] button[type=submit]').forEach(function (btn) {
      if (btn.dataset.label) btn.textContent = btn.dataset.label;
      btn.disabled = false;
    });
  });
})();