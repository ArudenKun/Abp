(function ($) {
    'use strict';

    $(function () {
        $('#apiCurrentUser').text(
            abp.currentUser.isAuthenticated
                ? abp.currentUser.userName
                : 'Anonymous'
        );
        $('#apiWelcomeSetting').text(abp.setting.get('SampleApp.WelcomeMessage') || '-');
        $('#apiMaxBooksSetting').text(abp.setting.get('SampleApp.MaxBookCount') || '-');
        $('#apiAuth').text(
            abp.auth.isGranted('SampleApp.Books.Create')
                ? 'Granted'
                : 'Not granted'
        );
        $('#apiRoles').text(
            abp.currentUser.roles && abp.currentUser.roles.length
                ? abp.currentUser.roles.join(', ')
                : '-'
        );
        $('#apiProxy').text(
            abp.services && abp.services.app && abp.services.app.book
                ? 'abp.services.app.book'
                : 'Unavailable'
        );
        $('#apiClock').text(
            abp.clock.normalizeToLocaleString(abp.pageLoadTime, {
                year: 'numeric',
                month: '2-digit',
                day: '2-digit',
                hour: '2-digit',
                minute: '2-digit'
            })
        );
        $('#apiResourceLoader').text(
            abp.ResourceLoader && abp.ResourceLoader.loadStyle
                ? 'loadScript / loadStyle'
                : 'Unavailable'
        );
    });

})(jQuery);
