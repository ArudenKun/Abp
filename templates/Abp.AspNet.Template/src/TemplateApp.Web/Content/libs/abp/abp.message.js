var abp = window.abp = window.abp || {};
abp.libs = abp.libs || {};
abp.message = abp.message || {};

(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    if (typeof window.Swal === 'undefined' || !window.Swal || !window.Swal.fire) {
        return;
    }

    /* DEFAULTS *************************************************/

    abp.libs = abp.libs || {};
    abp.libs.sweetAlert = {
        config: {
            'default': {
                confirmButtonText: 'Ok',
                denyButtonText: 'No',
                cancelButtonText: 'Cancel',
                buttonsStyling: false,
                customClass: {
                    confirmButton: 'btn btn-primary',
                    cancelButton: 'btn btn-outline-primary mx-2',
                    denyButton: 'btn btn-outline-primary mx-2'
                }
            },
            info: {
                icon: 'info'
            },
            success: {
                icon: 'success'
            },
            warn: {
                icon: 'warning'
            },
            error: {
                icon: 'error'
            },
            confirm: {
                icon: 'warning',
                title: 'Are you sure?',
                confirmButtonText: 'Yes',
                showCancelButton: true,
                reverseButtons: true
            },
            prompt: {
                icon: 'question',
                input: 'text',
                showCancelButton: true,
                reverseButtons: true
            }
        }
    };

    /* MESSAGE **************************************************/

    abp.utils = abp.utils || {};
    abp.utils.htmlEscape = abp.utils.htmlEscape || function (str) {
        return str;
    };

    var showMessage = function (type, message, title) {
        var opts = $.extend(
            {},
            abp.libs.sweetAlert.config['default'],
            abp.libs.sweetAlert.config[type],
            {
                title: title,
                html: abp.utils.htmlEscape(message).replace(/\n/g, '<br>')
            }
        );

        return $.Deferred(function ($dfd) {
            window.Swal.fire(opts).then(function () {
                $dfd.resolve();
            }, function () {
                $dfd.resolve();
            });
        }).promise();
    };

    abp.message.info = function (message, title) {
        return showMessage('info', message, title);
    };

    abp.message.success = function (message, title) {
        return showMessage('success', message, title);
    };

    abp.message.warn = function (message, title) {
        return showMessage('warn', message, title);
    };

    abp.message.error = function (message, title) {
        return showMessage('error', message, title);
    };

    abp.message.confirm = function (message, titleOrCallback, callback) {
        var userOpts = {
            text: message
        };

        if (typeof titleOrCallback === 'function') {
            callback = titleOrCallback;
        } else if (titleOrCallback) {
            userOpts.title = titleOrCallback;
        }

        var opts = $.extend(
            {},
            abp.libs.sweetAlert.config['default'],
            abp.libs.sweetAlert.config.confirm,
            userOpts
        );

        return $.Deferred(function ($dfd) {
            window.Swal.fire(opts).then(function (result) {
                var value = result && result.isConfirmed;
                if (callback) {
                    callback(value);
                }
                $dfd.resolve(value);
            }, function () {
                if (callback) {
                    callback(false);
                }
                $dfd.resolve(false);
            });
        }).promise();
    };

    abp.message.prompt = function (message, titleOrOptionsOrCallback, callback) {
        var userOpts = {
            html: abp.utils.htmlEscape(message).replace(/\n/g, '<br>')
        };

        if (typeof titleOrOptionsOrCallback === 'function') {
            callback = titleOrOptionsOrCallback;
        } else if (typeof titleOrOptionsOrCallback === 'string') {
            userOpts.title = titleOrOptionsOrCallback;
        } else if ($.isPlainObject(titleOrOptionsOrCallback)) {
            userOpts = $.extend(userOpts, titleOrOptionsOrCallback);
        }

        var opts = $.extend(
            {},
            abp.libs.sweetAlert.config['default'],
            abp.libs.sweetAlert.config.prompt,
            userOpts
        );

        return $.Deferred(function ($dfd) {
            window.Swal.fire(opts).then(function (result) {
                var value = result && result.isConfirmed ? result.value : null;
                if (callback) {
                    callback(value);
                }
                $dfd.resolve(value);
            }, function () {
                if (callback) {
                    callback(null);
                }
                $dfd.resolve(null);
            });
        }).promise();
    };

})(jQuery);
