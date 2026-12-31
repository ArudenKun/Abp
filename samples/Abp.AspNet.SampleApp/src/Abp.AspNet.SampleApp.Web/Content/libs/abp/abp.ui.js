var abp = window.abp = window.abp || {};

(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.ui = abp.ui || {};

    var blockedElements = [];

    function getOptionElement(options) {
        if (!options || !options.elm) {
            return $(document.body);
        }

        var element = options.elm;
        return $(element);
    }

    function createOverlay() {
        var $overlay = $('<div class="abp-ui-block-overlay"><div class="abp-ui-busy-spinner" style="display:none;"></div></div>');
        return $overlay;
    }

    function findBlockedIndex($element) {
        for (var i = 0; i < blockedElements.length; i++) {
            if (blockedElements[i].$el.is($element)) {
                return i;
            }
        }

        return -1;
    }

    function block(options) {
        if (!options) {
            options = {};
        } else if (typeof options === 'string' || options.jquery || options.nodeType) {
            options = { elm: options };
        }

        var $element = getOptionElement(options);
        if (!$element.length) {
            return;
        }

        var isBody = $element.is(document.body) || $element.is(document.documentElement);

        if (isBody) {
            $element = $(document.body);
        }

        var existingIndex = findBlockedIndex($element);
        var overlayRecord;

        if (existingIndex >= 0) {
            overlayRecord = blockedElements[existingIndex];
        } else {
            var $overlay = createOverlay();

            if (isBody) {
                $overlay.addClass('abp-ui-block-overlay-page');
                $overlay.appendTo(document.body);
            } else {
                var originalPosition = $element.css('position');
                if (originalPosition === 'static') {
                    $element.data('abp-ui-original-position', originalPosition);
                    $element.css('position', 'relative');
                }

                $overlay.appendTo($element);
            }

            overlayRecord = {
                $el: $element,
                $overlay: $overlay,
                isBody: isBody,
                busy: false,
                count: 0
            };
            blockedElements.push(overlayRecord);
        }

        overlayRecord.count++;

        if (options.busy) {
            overlayRecord.busy = true;
            overlayRecord.$overlay.find('.abp-ui-busy-spinner').show();
        }

        if (options.promise) {
            var promise = options.promise;
            var clear = function () {
                unblock(options);
            };

            if (typeof promise.always === 'function') {
                promise.always(clear);
            } else if (typeof promise['finally'] === 'function') {
                promise['finally'](clear);
            } else if (typeof promise.then === 'function') {
                promise.then(clear, clear);
            }
        }

        return overlayRecord.$overlay;
    }

    function unblock(options) {
        if (!options) {
            options = {};
        } else if (typeof options === 'string' || options.jquery || options.nodeType) {
            options = { elm: options };
        }

        var $element;
        if (options.elm) {
            $element = $(options.elm);
        } else {
            $element = $(document.body);
        }

        var index = findBlockedIndex($element);
        if (index < 0) {
            return;
        }

        var record = blockedElements[index];
        record.count--;

        if (record.count > 0 && !options.force) {
            return;
        }

        record.$overlay.remove();

        if (!record.isBody) {
            var originalPosition = record.$el.data('abp-ui-original-position');
            if (originalPosition) {
                record.$el.css('position', originalPosition);
                record.$el.removeData('abp-ui-original-position');
            }
        }

        blockedElements.splice(index, 1);
    }

    abp.ui.block = function (options) {
        return block(options);
    };

    abp.ui.unblock = function (options) {
        if (options === true) {
            options = { force: true };
        }
        return unblock(options);
    };

    function isPromiseLike(value) {
        return !!value && (
            typeof value.always === 'function' ||
            typeof value['finally'] === 'function' ||
            typeof value.then === 'function'
        );
    }

    abp.ui.setBusy = function (elm, optionsOrPromise) {
        var options;

        if (typeof elm === 'string' || (elm && (elm.jquery || elm.nodeType))) {
            options = { elm: elm, busy: true };
            if (optionsOrPromise) {
                if (isPromiseLike(optionsOrPromise)) {
                    options.promise = optionsOrPromise;
                } else if (typeof optionsOrPromise === 'object') {
                    options = $.extend(true, {}, optionsOrPromise, { elm: elm, busy: true });
                }
            }
        } else if (isPromiseLike(elm)) {
            options = { busy: true, promise: elm };
        } else if (elm && typeof elm === 'object') {
            options = $.extend(true, {}, elm, { busy: true });
            if (!isPromiseLike(options.promise) && isPromiseLike(elm)) {
                options.promise = elm;
            }
        } else {
            options = { busy: true };
        }

        return block(options);
    };

    abp.ui.clearBusy = function (elm) {
        if (typeof elm === 'string' || (elm && (elm.jquery || elm.nodeType))) {
            return unblock({ elm: elm, force: true });
        }

        return unblock({ force: true });
    };

})(jQuery);
