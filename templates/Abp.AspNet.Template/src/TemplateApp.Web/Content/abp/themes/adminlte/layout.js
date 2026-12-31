$(function () {
    var currentPath = window.location.pathname.toLowerCase();
    $('.sidebar-menu a.nav-link').each(function () {
        var href = $(this).attr('href');
        if (!href || href === '#' || href.charAt(0) !== '/') {
            return;
        }

        var linkPath = href.split('?')[0].toLowerCase();
        if (currentPath === linkPath || (linkPath !== '/' && currentPath.indexOf(linkPath + '/') === 0)) {
            $(this).addClass('active');
            $(this).parents('.nav-item').addClass('menu-open');
            $(this).parents('.nav-item').children('.nav-link').addClass('active');
        }
    });
});
