var abp = window.abp = window.abp || {};

(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    $.fn.findWithSelf = function (selector) {
        return this.filter(selector).add(this.find(selector));
    };

    $.fn.buttonBusy = function (isBusy) {
        return $(this).each(function () {
            var $button = $(this);
            var $icon = $button.find('i');
            var $buttonInnerSpan = $button.find('span');

            if (isBusy === undefined) {
                isBusy = true;
            }

            if (isBusy) {
                if ($button.hasClass('button-busy')) {
                    return;
                }

                $button.attr('disabled', 'disabled');

                if ($icon.length) {
                    $button.data('iconOriginalClasses', $icon.attr('class'));
                    $icon.removeClass();
                    $icon.addClass('fa fa-spin fa-spinner');
                }

                if ($buttonInnerSpan.length && $button.attr('data-busy-text')) {
                    $button.data('buttonOriginalText', $buttonInnerSpan.html());
                    if ($button.data('busy-text-is-html')) {
                        $buttonInnerSpan.html($button.attr('data-busy-text'));
                    } else {
                        $buttonInnerSpan.text($button.attr('data-busy-text'));
                    }
                }

                $button.addClass('button-busy');
            } else {
                if (!$button.hasClass('button-busy')) {
                    return;
                }

                $button.removeAttr('disabled');

                if ($icon.length && $button.data('iconOriginalClasses')) {
                    $icon.removeClass();
                    $icon.addClass($button.data('iconOriginalClasses'));
                }

                if ($buttonInnerSpan.length && $button.data('buttonOriginalText')) {
                    $buttonInnerSpan.html($button.data('buttonOriginalText'));
                }

                $button.removeClass('button-busy');
            }
        });
    };

    var toCamelCase = function (str) {
        return String(str)
            .replace(/(^[A-Z])/, function (value) { return value.toLowerCase(); })
            .replace(/((\.)[A-Z])/g, function (value) { return value.toLowerCase(); });
    };

    $.fn.serializeFormToObject = function (camelCase) {
        var data = $(this).serializeArray();

        $(this).find('input[type=checkbox]').each(function () {
            if (!$(this).is(':checked')) {
                data.push({ name: this.name, value: false });
            }
        });

        $(':disabled[name]', this).each(function () {
            var value;
            if ($(this).is(':checkbox')) {
                value = $(this).is(':checked');
            } else {
                value = $(this).val();
            }
            data.push({ name: this.name, value: value });
        });

        var obj = {};
        var useCamelCase = camelCase !== undefined ? camelCase : true;

        data.forEach(function (item) {
            var itemName = useCamelCase ? toCamelCase(item.name) : item.name;
            var names = itemName.split('.');
            var current = obj;

            for (var i = 0; i < names.length; i++) {
                var name = names[i];
                if (i === names.length - 1) {
                    current[name] = item.value;
                } else {
                    if (!current[name] || typeof current[name] !== 'object') {
                        current[name] = {};
                    }
                    current = current[name];
                }
            }
        });

        return obj;
    };

    $.fn.focusEndOfText = function () {
        return this.each(function () {
            var $this = $(this);
            window.setTimeout(function () {
                $this.focus();
                if ($this[0] && $this[0].setSelectionRange) {
                    $this[0].setSelectionRange(10000, 10000);
                }
            }, 0);
        });
    };

    function hideBootstrapModal($modal) {
        var element = $modal[0];
        if (!element) {
            return;
        }

        var instance = $modal.data('abp-modal-instance');
        if (!instance && window.bootstrap && window.bootstrap.Modal) {
            instance = window.bootstrap.Modal.getInstance(element);
        }

        if (instance) {
            instance.hide();
        } else if ($modal.modal) {
            $modal.modal('hide');
        }
    }

    $.fn.needConfirmationOnUnsavedClose = function ($modal) {
        var $form = $(this);
        var formSaved = false;
        var unEditedForm;

        $modal.on('shown.bs.modal', function () {
            unEditedForm = JSON.stringify($form.serializeFormToObject());
        });

        $modal.on('hide.bs.modal', function (e) {
            if (unEditedForm === undefined) {
                return;
            }

            var thereAreUnsavedChanges =
                JSON.stringify($form.serializeFormToObject()) !== unEditedForm;

            if (!formSaved && thereAreUnsavedChanges) {
                e.preventDefault();
                abp.message.confirm(
                    'You have unsaved changes. Are you sure you want to close?',
                    function (result) {
                        if (result) {
                            formSaved = true;
                            hideBootstrapModal($modal);
                        }
                    }
                );
            }
        });

        $form.on('abp-ajax-success', function () {
            formSaved = true;
        });

        return this;
    };

    $.fn.abpAjaxForm = function (userOptions) {
        var $form = $(this);
        userOptions = userOptions || {};

        var formSubmitting = $.extend({
            disableSubmitButtonBusy: false,
            disableOtherButtonsBusy: false
        }, userOptions.formSubmitting || {});

        $form.on('submit', function (e) {
            e.preventDefault();

            if (userOptions.beforeSubmit &&
                userOptions.beforeSubmit.call($form[0], $form.serializeArray(), $form) === false) {
                return;
            }

            if ($.fn.valid && $form.valid && !$form.valid()) {
                return;
            }

            var submitButtons = $form.find('button[type=submit], input[type=submit]');
            if (!formSubmitting.disableSubmitButtonBusy) {
                if (submitButtons.length === 1) {
                    submitButtons.buttonBusy(true);
                } else if (submitButtons.length > 1 && document.activeElement) {
                    $(document.activeElement).buttonBusy(true);
                }
            }

            var otherButtons = $form.find('button[type!=submit]');
            if (!formSubmitting.disableOtherButtonsBusy) {
                otherButtons.prop('disabled', true);
            }

            var data = $form.serializeFormToObject();
            var options = $.extend({
                url: $form.attr('action') || window.location.href,
                type: ($form.attr('method') || 'POST').toUpperCase(),
                contentType: 'application/json',
                data: JSON.stringify(data)
            }, userOptions.ajaxOptions || {});

            if (typeof options.data !== 'string') {
                options.data = JSON.stringify(options.data);
            }

            var request = abp.ajax(options);

            request.done(function (result, textStatus, jqXHR) {
                $form.trigger('abp-ajax-success', [result, jqXHR]);
                if (userOptions.success) {
                    userOptions.success.call($form[0], result, textStatus, jqXHR, $form);
                }
            }).fail(function (error, jqXHR) {
                $form.trigger('abp-ajax-error', [error, jqXHR]);
                if (userOptions.error) {
                    userOptions.error.call($form[0], error, jqXHR);
                }
            }).always(function () {
                submitButtons.buttonBusy(false);
                if (!formSubmitting.disableOtherButtonsBusy) {
                    otherButtons.prop('disabled', false);
                }
                if (userOptions.complete) {
                    userOptions.complete.call($form[0], $form);
                }
            });
        });

        return $form;
    };

})(jQuery);
