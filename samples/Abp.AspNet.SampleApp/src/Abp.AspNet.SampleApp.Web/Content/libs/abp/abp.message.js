var abp = window.abp = window.abp || {};

(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.libs = abp.libs || {};

    abp.message = abp.message || {};

    var escape = function (str) {
        if (abp.utils && abp.utils.htmlEscape) {
            return abp.utils.htmlEscape(str);
        }

        return String(str === undefined || str === null ? '' : str)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;');
    };

    function hasSweetAlert() {
        return typeof window.Swal !== 'undefined' && window.Swal && window.Swal.fire;
    }

    function showMessage(type, message, title) {
        var text = message === undefined || message === null ? '' : String(message);

        if (hasSweetAlert()) {
            var icons = {
                info: 'info',
                success: 'success',
                warn: 'warning',
                error: 'error'
            };

            return $.Deferred(function ($dfd) {
                window.Swal.fire({
                    icon: icons[type] || 'info',
                    title: title || '',
                    html: escape(text).replace(/\n/g, '<br>'),
                    confirmButtonText: abp.localization.abpUi('Ok')
                }).then(function () {
                    $dfd.resolve();
                }, function () {
                    $dfd.resolve();
                });
            }).promise();
        }

        return $.Deferred(function ($dfd) {
            var fullMessage = title ? title + '\n\n' + text : text;
            if (window.alert) {
                window.alert(fullMessage);
            }
            $dfd.resolve();
        }).promise();
    }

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
        if (typeof titleOrCallback === 'function') {
            callback = titleOrCallback;
            titleOrCallback = null;
        }

        if (hasSweetAlert()) {
            return $.Deferred(function ($dfd) {
                window.Swal.fire({
                    icon: 'warning',
                    title: titleOrCallback || abp.localization.abpUi('AreYouSure'),
                    text: message === undefined || message === null ? '' : String(message),
                    showCancelButton: true,
                    reverseButtons: true,
                    confirmButtonText: abp.localization.abpUi('Yes'),
                    cancelButtonText: abp.localization.abpUi('No')
                }).then(function (result) {
                    var accepted = !!(result && result.isConfirmed);
                    if (callback) {
                        callback(accepted);
                    }
                    $dfd.resolve(accepted);
                }, function () {
                    if (callback) {
                        callback(false);
                    }
                    $dfd.resolve(false);
                });
            }).promise();
        }

        return $.Deferred(function ($dfd) {
            var accepted = window.confirm
                ? window.confirm(titleOrCallback ? titleOrCallback + '\n\n' + message : message)
                : false;
            if (callback) {
                callback(accepted);
            }
            $dfd.resolve(accepted);
        }).promise();
    };

    abp.message.prompt = function (message, titleOrOptionsOrCallback, callback) {
        var title = null;
        if (typeof titleOrOptionsOrCallback === 'function') {
            callback = titleOrOptionsOrCallback;
        } else if (typeof titleOrOptionsOrCallback === 'string') {
            title = titleOrOptionsOrCallback;
        }

        if (hasSweetAlert()) {
            return $.Deferred(function ($dfd) {
                window.Swal.fire({
                    icon: 'question',
                    title: title || message,
                    input: 'text',
                    showCancelButton: true,
                    confirmButtonText: abp.localization.abpUi('Ok'),
                    cancelButtonText: abp.localization.abpUi('Cancel')
                }).then(function (result) {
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
        }

        return $.Deferred(function ($dfd) {
            var value = window.prompt ? window.prompt(message, '') : null;
            if (callback) {
                callback(value);
            }
            $dfd.resolve(value);
        }).promise();
    };

})(jQuery);
