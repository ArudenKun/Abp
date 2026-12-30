var abp = window.abp = window.abp || {};

(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.notify = abp.notify || {};

    function hasToastr() {
        return typeof window.toastr !== 'undefined' && window.toastr;
    }

    function ensureContainer() {
        var container = document.getElementById('abp-toast-container');
        if (!container) {
            container = document.createElement('div');
            container.id = 'abp-toast-container';
            container.className = 'abp-toast-container';
            container.style.position = 'fixed';
            container.style.right = '24px';
            container.style.bottom = '24px';
            container.style.zIndex = '1090';
            document.body.appendChild(container);
        }
        return container;
    }

    function showToast(type, message, title) {
        var text = message === undefined || message === null ? '' : String(message);

        if (hasToastr() && window.toastr[type]) {
            return window.toastr[type](text, title || '');
        }

        if (window.jQuery && window.bootstrap && window.bootstrap.Toast) {
            var container = ensureContainer();
            var el = document.createElement('div');
            el.className = 'toast show align-items-center border-0 mb-2 text-bg-' +
                (type === 'warning' ? 'warning' : type);
            el.setAttribute('role', 'alert');
            el.setAttribute('aria-live', 'assertive');
            el.setAttribute('aria-atomic', 'true');

            var body = document.createElement('div');
            body.className = 'd-flex';
            var messageEl = document.createElement('div');
            messageEl.className = 'toast-body';
            messageEl.textContent = title ? title + ': ' + text : text;
            body.appendChild(messageEl);
            el.appendChild(body);
            container.appendChild(el);

            window.setTimeout(function () {
                if (el.parentNode) {
                    el.parentNode.removeChild(el);
                }
            }, 4000);

            return;
        }

        abp.log.info(type + ': ' + text);
    }

    abp.notify.info = function (message, title) {
        return showToast('info', message, title);
    };

    abp.notify.success = function (message, title) {
        return showToast('success', message, title);
    };

    abp.notify.warn = function (message, title) {
        return showToast('warning', message, title);
    };

    abp.notify.error = function (message, title) {
        return showToast('error', message, title);
    };

})(jQuery);
