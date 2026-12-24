// Закрывает выпадающее меню (реализовано на <details>) при клике вне меню
// и при переходе по ссылке. Работает и на интерактивных, и на статических
// SSR-страницах (например, /Account/*), где Blazor-обработчики не активны.
document.addEventListener('click', function (event) {
    document.querySelectorAll('details.menu-wrapper').forEach(function (details) {
        if (!details.contains(event.target)) {
            details.removeAttribute('open');
        } else if (event.target.closest('a, button[type="submit"]')) {
            details.removeAttribute('open');
        }
    });
});
