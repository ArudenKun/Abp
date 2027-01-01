var abp = window.abp = window.abp || {};

(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    function getAntiForgeryToken() {
        if (abp.security && abp.security.antiForgery && abp.security.antiForgery.getToken) {
            var cookieToken = abp.security.antiForgery.getToken();
            if (cookieToken) {
                return cookieToken;
            }
        }

        var tokenInput = $('input[name="__RequestVerificationToken"]').first();
        return tokenInput.length && tokenInput.val() ? tokenInput.val() : null;
    }

    function getAntiForgeryHeaderName() {
        return (abp.security && abp.security.antiForgery && abp.security.antiForgery.tokenHeaderName)
            || 'RequestVerificationToken';
    }

    abp.ajax = function (userOptions) {
        userOptions = userOptions || {};

        var options = $.extend(true, {}, abp.ajax.defaultOpts, userOptions);
        var oldBeforeSend = options.beforeSend;

        options.beforeSend = function (xhr, settings) {
            if (oldBeforeSend) {
                oldBeforeSend.call(this, xhr, settings);
            }

            if (!xhr._abpAntiForgeryTokenSet) {
                var headerName = getAntiForgeryHeaderName();
                if (!settings || !settings.headers || settings.headers[headerName] === undefined) {
                    var token = getAntiForgeryToken();
                    if (token) {
                        xhr.setRequestHeader(headerName, token);
                        xhr._abpAntiForgeryTokenSet = true;
                    }
                }
            }
        };

        options.success = undefined;
        options.error = undefined;

        var $dfd = $.Deferred();
        var promise = $dfd.promise();

        var jqXHR = $.ajax(options);
        promise.jqXHR = jqXHR;

        jqXHR
            .done(function (data, textStatus, jqXHR) {
                if (data && data.__abp) {
                    abp.ajax.handleResponse(data, userOptions, $dfd, jqXHR);
                } else {
                    $dfd.resolve(data);
                    if (userOptions.success) {
                        userOptions.success(data);
                    }
                }
            })
            .fail(function (jqXHR) {
                var errorJson = abp.ajax.getResponseJson(jqXHR);

                if (errorJson && errorJson.__abp) {
                    abp.ajax.handleResponse(errorJson, userOptions, $dfd, jqXHR);
                    return;
                }

                if (abp.ajax.isAbpErrorResponse(jqXHR, errorJson)) {
                    abp.ajax.handleAbpErrorResponse(
                        abp.ajax.getErrorInfo(errorJson),
                        userOptions,
                        $dfd,
                        jqXHR
                    );
                    return;
                }

                abp.ajax.handleNonAbpErrorResponse(jqXHR, userOptions, $dfd);
            });

        return promise;
    };

    $.extend(abp.ajax, {
        defaultOpts: {
            dataType: 'json',
            type: 'GET',
            contentType: 'application/json'
        },

        defaultError: {
            message: 'An error has occurred!',
            details: 'Error detail not sent by server.'
        },

        defaultError401: {
            message: 'You are not authenticated!',
            details: 'You should be authenticated (sign in) in order to perform this operation.'
        },

        defaultError403: {
            message: 'You are not authorized!',
            details: 'You are not allowed to perform this operation.'
        },

        defaultError404: {
            message: 'Resource not found!',
            details: 'The resource requested could not found on the server.'
        },

        loginUrl: null,

        ajaxSendHandler: function (event, request, settings) {
            if (request && request._abpAntiForgeryTokenSet) {
                return;
            }

            var token = getAntiForgeryToken();

            if (!token) {
                return;
            }

            var headerName = getAntiForgeryHeaderName();
            if (!settings || !settings.headers || settings.headers[headerName] === undefined) {
                request.setRequestHeader(headerName, token);
                if (request) {
                    request._abpAntiForgeryTokenSet = true;
                }
            }
        },

        getResponseJson: function (jqXHR) {
            if (!jqXHR) {
                return null;
            }

            if (jqXHR.responseJSON) {
                return jqXHR.responseJSON;
            }

            if (jqXHR.responseText) {
                try {
                    return JSON.parse(jqXHR.responseText);
                } catch (e) {
                    return null;
                }
            }

            return null;
        },

        isAbpErrorResponse: function (jqXHR, responseJson) {
            if (jqXHR && jqXHR.getResponseHeader && jqXHR.getResponseHeader('_AbpErrorFormat') === 'true') {
                return true;
            }

            return !!(responseJson && responseJson.error);
        },

        getErrorInfo: function (responseJson) {
            if (!responseJson) {
                return abp.ajax.defaultError;
            }

            if (responseJson.error) {
                return responseJson.error;
            }

            if (responseJson.exceptionMessage) {
                return {
                    message: responseJson.message || 'An error has occurred!',
                    details: responseJson.exceptionMessage
                };
            }

            if (responseJson.message) {
                return responseJson;
            }

            return abp.ajax.defaultError;
        },

        buildErrorMessage: function (error) {
            error = error || abp.ajax.defaultError;

            var message = error.message || abp.ajax.defaultError.message;
            var lines = [message];

            if (error.validationErrors && error.validationErrors.length) {
                for (var i = 0; i < error.validationErrors.length; i++) {
                    var item = error.validationErrors[i] || {};
                    var members = item.members && item.members.length
                        ? item.members.join(', ') + ': '
                        : '';
                    lines.push(members + (item.message || ''));
                }
            }

            if (error.details) {
                lines.push(error.details);
            }

            return lines.join('\n');
        },

        logError: function (error) {
            if (!error) {
                return;
            }

            abp.log.warn('ABP AJAX error: ' + (error.message || ''), error);
        },

        showError: function (error) {
            var text = abp.ajax.buildErrorMessage(error);
            if (abp.message && abp.message.error) {
                return abp.message.error(text);
            }

            if (window.alert) {
                window.alert(text);
            }

            return $.Deferred().resolve().promise();
        },

        handleResponse: function (data, userOptions, $dfd, jqXHR) {
            if (data.success) {
                $dfd.resolve(data.result);
                if (userOptions && userOptions.success) {
                    userOptions.success(data.result);
                }
                return;
            }

            var error = data.error || abp.ajax.defaultError;

            if (!userOptions || userOptions.abpHandleError !== false) {
                abp.ajax.logError(error);
                var messagePromise = abp.ajax.showError(error);

                if (data.unAuthorizedRequest || (jqXHR && jqXHR.status === 401)) {
                    abp.ajax.handleUnAuthorizedRequest(messagePromise);
                }
            }

            if (userOptions && userOptions.error) {
                userOptions.error(jqXHR, error);
            }

            $dfd.reject(error);
        },

        handleAbpErrorResponse: function (error, userOptions, $dfd, jqXHR) {
            if (!userOptions || userOptions.abpHandleError !== false) {
                abp.ajax.logError(error);
                var messagePromise = abp.ajax.showError(error);

                if (jqXHR && jqXHR.status === 401) {
                    abp.ajax.handleUnAuthorizedRequest(messagePromise);
                } else if (jqXHR && jqXHR.status === 403 && abp.event) {
                    abp.event.trigger('abp.ajax.forbidden', error);
                }
            }

            if (userOptions && userOptions.error) {
                userOptions.error(jqXHR, error);
            }

            $dfd.reject(error);
        },

        handleNonAbpErrorResponse: function (jqXHR, userOptions, $dfd) {
            var status = jqXHR ? jqXHR.status : 0;
            var error = abp.ajax.defaultError;

            if (status === 401) {
                error = abp.ajax.defaultError401;
            } else if (status === 403) {
                error = abp.ajax.defaultError403;
            } else if (jqXHR && jqXHR.responseJSON) {
                error = abp.ajax.getErrorInfo(jqXHR.responseJSON);
            }

            if (!userOptions || userOptions.abpHandleError !== false) {
                abp.ajax.showError(error);

                if (status === 401) {
                    abp.ajax.handleUnAuthorizedRequest();
                } else {
                    abp.ajax.handleErrorStatusCode(status);
                }
            }

            if (userOptions && userOptions.error) {
                userOptions.error(jqXHR, error);
            }

            $dfd.reject(error);
        },

        handleErrorStatusCode: function (status) {
            if (status === 401) {
                abp.ajax.handleUnAuthorizedRequest();
            } else if (abp.event) {
                abp.event.trigger('abp.ajax.error', status);
            }
        },

        handleUnAuthorizedRequest: function (messagePromise) {
            var done = function () {
                if (abp.event) {
                    abp.event.trigger('abp.ajax.unauthorized');
                }

                if (abp.ajax.loginUrl) {
                    var returnUrl = encodeURIComponent(window.location.pathname + window.location.search);
                    var separator = abp.ajax.loginUrl.indexOf('?') >= 0 ? '&' : '?';
                    window.location.href = abp.ajax.loginUrl + separator + 'returnUrl=' + returnUrl;
                }
            };

            if (messagePromise && messagePromise.always) {
                messagePromise.always(done);
            } else {
                done();
            }
        }
    });

})(jQuery);
