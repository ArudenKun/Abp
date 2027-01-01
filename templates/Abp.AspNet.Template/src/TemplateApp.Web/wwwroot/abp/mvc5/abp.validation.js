var abp = window.abp = window.abp || {};

(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.validation = abp.validation || {};

    function getFieldByMember($form, member) {
        if (!member) {
            return $();
        }

        var normalized = String(member).trim();
        var lastDot = normalized.lastIndexOf('.');
        if (lastDot >= 0) {
            normalized = normalized.substring(lastDot + 1);
        }

        if (!normalized) {
            return $();
        }

        var lowerName = normalized.toLowerCase();
        var extraPropertyName = lowerName;
        var extraMatch = /^extraproperties(?:[.\[])?([^\]]+)\]?$/i.exec(lowerName);
        if (extraMatch) {
            extraPropertyName = extraMatch[1].toLowerCase();
        }

        var candidates = [
            lowerName,
            extraPropertyName,
            'extraproperties[' + extraPropertyName + ']',
            'extraproperties.' + extraPropertyName,
            'extraproperties_' + extraPropertyName.replace(/[^a-z0-9]/g, '_')
        ];

        var $field = $form.find(':input[name]').filter(function () {
            var name = (this.name || '').toLowerCase();
            return candidates.indexOf(name) >= 0;
        }).first();

        if ($field.length &&
            $field.is('input[type="hidden"]') &&
            $field.closest('abp-date-picker,abp-date-range-picker').length) {
            return $field.closest('abp-date-picker,abp-date-range-picker')
                .find('.input-group input[type="text"]')
                .first();
        }

        return $field;
    }

    function getOrCreateFeedback($field) {
        var $feedback = $field.next('.invalid-feedback[data-abp-validation-feedback="true"]');
        if (!$feedback.length) {
            $feedback = $('<div class="invalid-feedback" data-abp-validation-feedback="true"></div>');
            $field.after($feedback);
        }

        var id = $field.attr('id');
        if (id) {
            var feedbackId = id + 'ValidationMessage';
            $feedback.attr('id', feedbackId);
            $field.attr('aria-describedby', feedbackId);
        }

        return $feedback;
    }

    function clearFieldError($field) {
        $field.removeClass('is-invalid').removeAttr('aria-invalid');
        var $feedback = $field.next('.invalid-feedback[data-abp-validation-feedback="true"]');
        if ($feedback.length) {
            $feedback.empty();
        }
    }

    function addFieldError($field, message) {
        if (!$field || !$field.length) {
            return;
        }

        $field.addClass('is-invalid').removeClass('is-valid').attr('aria-invalid', 'true');

        var $feedback = getOrCreateFeedback($field);
        var text = message === undefined || message === null ? '' : String(message);
        var exists = $feedback.find('.abp-validation-message').filter(function () {
            return $(this).text() === text;
        }).length > 0;

        if (!exists) {
            $('<div class="abp-validation-message"></div>').text(text).appendTo($feedback);
        }
    }

    function getOrCreateSummary($form) {
        var $summary = $form.find('.abp-validation-summary').first();
        if ($summary.length) {
            return $summary;
        }

        $summary = $('<div class="alert alert-danger abp-validation-summary" role="alert"></div>');
        var $body = $form.find('.modal-body').first();
        if ($body.length) {
            $body.prepend($summary);
        } else {
            $form.prepend($summary);
        }

        return $summary;
    }

    function showSummary($form, messages) {
        var $summary = getOrCreateSummary($form);
        $summary.empty();
        $summary.append(
            $('<div class="fw-semibold mb-1"></div>').text('Please fix the following validation errors:')
        );

        var $list = $('<ul class="mb-0"></ul>');
        for (var i = 0; i < messages.length; i++) {
            $list.append($('<li></li>').text(messages[i]));
        }
        $summary.append($list);
    }

    function focusFirstInvalid($form) {
        var $first = $form.find('.is-invalid').filter(':visible').first();
        if (!$first.length) {
            $first = $form.find('.is-invalid').first();
        }

        if ($first.length && $first.is(':input')) {
            $first.trigger('focus');
        }
    }

    $.extend(abp.validation, {
        bindForm: function ($form) {
            if (!$form || !$form.length || $form.data('abp-validation-bound')) {
                return;
            }

            $form.data('abp-validation-bound', true);
            $form.on('input change', 'input, select, textarea', function () {
                clearFieldError($(this));
            });
        },

        clearErrors: function ($form) {
            if (!$form || !$form.length) {
                return;
            }

            $form.find('.is-invalid').removeClass('is-invalid').removeAttr('aria-invalid');
            $form.find('.invalid-feedback[data-abp-validation-feedback="true"]').empty();
            $form.find('.abp-validation-summary').remove();
            $form.removeClass('was-validated');
        },

        validateClient: function ($form) {
            if (!$form || !$form.length) {
                return true;
            }

            abp.validation.clearErrors($form);

            var firstInvalid = null;
            $form.find(':input').each(function () {
                var input = this;

                if (input.disabled || input.willValidate === false) {
                    return;
                }

                if (input.type === 'hidden' ||
                    input.type === 'button' ||
                    input.type === 'submit' ||
                    input.type === 'reset') {
                    return;
                }

                if (input.validity && input.validity.valid) {
                    return;
                }

                var message = input.validationMessage || 'This field is invalid.';
                addFieldError($(input), message);

                if (!firstInvalid) {
                    firstInvalid = input;
                }
            });

            if (firstInvalid) {
                $(firstInvalid).trigger('focus');
                return false;
            }

            return true;
        },

        showServerErrors: function ($form, error) {
            if (!$form || !$form.length) {
                return 0;
            }

            abp.validation.clearErrors($form);

            var validationErrors = error && error.validationErrors;
            if (!validationErrors || !validationErrors.length) {
                return 0;
            }

            var unmatchedMessages = [];

            for (var i = 0; i < validationErrors.length; i++) {
                var item = validationErrors[i] || {};
                var message = item.message || 'Validation error.';
                var members = item.members && item.members.length ? item.members : [''];
                var matched = false;

                for (var j = 0; j < members.length; j++) {
                    var $field = getFieldByMember($form, members[j]);
                    if ($field.length) {
                        addFieldError($field, message);
                        matched = true;
                    }
                }

                if (!matched) {
                    unmatchedMessages.push(message);
                }
            }

            if (unmatchedMessages.length) {
                showSummary($form, unmatchedMessages);
            }

            focusFirstInvalid($form);
            return validationErrors.length;
        },

        handleError: function ($form, error) {
            if (abp.validation.showServerErrors($form, error) > 0) {
                return true;
            }

            var message = error && error.message ? error.message : 'An error has occurred!';
            if (window.abp && abp.ajax && abp.ajax.buildErrorMessage) {
                message = abp.ajax.buildErrorMessage(error);
            }

            if (window.abp && abp.message && abp.message.error) {
                abp.message.error(message);
            }

            return false;
        }
    });

})(jQuery);
