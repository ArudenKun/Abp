var abp = window.abp = window.abp || {};

(function ($) {
    'use strict';

    abp.appPath = abp.appPath || '/';
    abp.pageLoadTime = abp.pageLoadTime || new Date();

    abp.toAbsAppPath = function (path) {
        if (!path) {
            return abp.appPath;
        }

        if (path.indexOf('/') === 0) {
            path = path.substring(1);
        }

        return abp.appPath + path;
    };

    /* LOGGING ***************************************************/

    abp.log = abp.log || {};

    function writeLog(level, args) {
        if (window.console && window.console[level]) {
            window.console[level].apply(window.console, args);
        } else if (window.console && window.console.log) {
            window.console.log.apply(window.console, args);
        }
    }

    abp.log.debug = function () { writeLog('debug', arguments); };
    abp.log.info = function () { writeLog('info', arguments); };
    abp.log.warn = function () { writeLog('warn', arguments); };
    abp.log.error = function () { writeLog('error', arguments); };

    /* UTILITIES *************************************************/

    abp.utils = abp.utils || {};

    abp.utils.formatString = function (format) {
        if (!format) {
            return '';
        }

        var args = Array.prototype.slice.call(arguments, 1);
        return format.replace(/\{(\d+)\}/g, function (match, index) {
            var value = args[parseInt(index, 10)];
            return value === undefined || value === null ? '' : value;
        });
    };

    abp.utils.isString = function (value) {
        return typeof value === 'string' || value instanceof String;
    };

    abp.utils.isFunction = function (value) {
        return typeof value === 'function';
    };

    abp.utils.htmlEscape = function (str) {
        if (str === undefined || str === null) {
            return '';
        }

        return String(str)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    };

    abp.utils.trim = function (str) {
        return str === undefined || str === null ? '' : String(str).replace(/^\s+|\s+$/g, '');
    };

    abp.utils.createNamespace = function (root, namespaceString) {
        if (!namespaceString) {
            return root;
        }

        var parts = String(namespaceString).split('.');
        var current = root;

        for (var i = 0; i < parts.length; i++) {
            var name = parts[i];
            if (!name) {
                continue;
            }

            if (!current[name]) {
                current[name] = {};
            }

            current = current[name];
        }

        return current;
    };

    abp.utils.buildQueryString = function (data) {
        if (!data) {
            return '';
        }

        var parts = [];

        if (Array.isArray(data)) {
            for (var i = 0; i < data.length; i++) {
                var item = data[i];
                if (!item || item.value === undefined) {
                    continue;
                }

                var value = item.value === null ? '' : item.value;
                parts.push(encodeURIComponent(item.name) + '=' + encodeURIComponent(value));
            }

            return parts.length > 0 ? '?' + parts.join('&') : '';
        }

        for (var key in data) {
            if (!Object.prototype.hasOwnProperty.call(data, key) || data[key] === undefined) {
                continue;
            }

            var value = data[key];
            if (value === null) {
                value = '';
            }

            parts.push(encodeURIComponent(key) + '=' + encodeURIComponent(value));
        }

        return parts.length > 0 ? '?' + parts.join('&') : '';
    };

    abp.utils.getQueryStringValue = function (name) {
        var query = window.location.search ? window.location.search.substring(1) : '';
        var vars = query.split('&');

        for (var i = 0; i < vars.length; i++) {
            var pair = vars[i].split('=');
            if (decodeURIComponent(pair[0] || '') === name) {
                return decodeURIComponent((pair[1] || '').replace(/\+/g, ' '));
            }
        }

        return null;
    };

    /* EVENTS ****************************************************/

    abp.event = abp.event || (function () {
        var handlers = {};

        return {
            on: function (eventName, handler) {
                if (!handlers[eventName]) {
                    handlers[eventName] = [];
                }

                handlers[eventName].push(handler);
            },

            off: function (eventName, handler) {
                if (!handlers[eventName]) {
                    return;
                }

                if (!handler) {
                    handlers[eventName] = [];
                    return;
                }

                var index = handlers[eventName].indexOf(handler);
                if (index >= 0) {
                    handlers[eventName].splice(index, 1);
                }
            },

            trigger: function (eventName) {
                var list = handlers[eventName];
                if (!list) {
                    return;
                }

                var args = Array.prototype.slice.call(arguments, 1);
                for (var i = 0; i < list.length; i++) {
                    try {
                        list[i].apply(null, args);
                    } catch (error) {
                        abp.log.error('Error in event handler for ' + eventName, error);
                    }
                }
            }
        };
    })();

    /* LOCALIZATION **********************************************/

    abp.localization = abp.localization || {};

    abp.localization.languages = abp.localization.languages || [];
    abp.localization.currentCulture = abp.localization.currentCulture || {};
    abp.localization.currentLanguage = abp.localization.currentLanguage || {};
    abp.localization.values = abp.localization.values || {};
    abp.localization.defaultResourceName = abp.localization.defaultResourceName || undefined;

    abp.localization.localize = function (key, sourceName) {
        sourceName = sourceName || abp.localization.defaultResourceName;

        var source = sourceName ? abp.localization.values[sourceName] : null;
        if (!source) {
            abp.log.warn('Could not find localization source: ' + sourceName);
            return key;
        }

        var value = source[key];
        if (value === undefined) {
            return key;
        }

        var args = Array.prototype.slice.call(arguments, 0);
        args.splice(1, 1);
        args[0] = value;

        return abp.utils.formatString.apply(this, args);
    };

    abp.localization.getSource = function (sourceName) {
        return function (key) {
            var args = Array.prototype.slice.call(arguments, 0);
            args.splice(1, 0, sourceName);
            return abp.localization.localize.apply(this, args);
        };
    };

    abp.localization.getResource = function (resourceName) {
        return abp.localization.getSource(resourceName);
    };

    abp.localization.isCurrentCulture = function (name) {
        return abp.localization.currentCulture &&
            abp.localization.currentCulture.name &&
            abp.localization.currentCulture.name.indexOf(name) === 0;
    };

    abp.localization.abpWeb = abp.localization.getSource('AbpWeb');
    abp.localization.abpUi = abp.localization.getSource('AbpUi');

    /* CURRENT USER / TENANT / MULTI TENANCY ********************/

    abp.currentUser = $.extend({
        isAuthenticated: false,
        id: null,
        tenantId: null,
        userName: null,
        name: null,
        surName: null,
        email: null,
        emailVerified: false,
        phoneNumber: null,
        phoneNumberVerified: false,
        roles: []
    }, abp.currentUser || {});

    abp.currentTenant = $.extend({
        id: null,
        name: null,
        isAvailable: false
    }, abp.currentTenant || {});

    abp.multiTenancy = $.extend({
        isEnabled: false
    }, abp.multiTenancy || {});

    abp.clock = $.extend({
        kind: 'Unspecified'
    }, abp.clock || {});

    abp.timing = $.extend({
        timeZone: {
            windows: null,
            iana: null
        }
    }, abp.timing || {});

    abp.application = $.extend({
        name: ''
    }, abp.application || {});

    /* AUTHORIZATION *********************************************/

    abp.auth = abp.auth || {};
    abp.auth.grantedPolicies = abp.auth.grantedPolicies || {};

    abp.auth.isAuthenticated = function () {
        return !!(abp.currentUser && abp.currentUser.isAuthenticated);
    };

    abp.auth.isGrantedPolicy = function (policyName) {
        return !!(abp.auth.grantedPolicies && abp.auth.grantedPolicies[policyName]);
    };

    abp.auth.hasPermission = function (permissionName) {
        return abp.auth.isGrantedPolicy(permissionName);
    };

    abp.auth.isGranted = abp.auth.hasPermission;

    /* SETTINGS **************************************************/

    abp.setting = abp.setting || {};
    abp.setting.values = abp.setting.values || {};

    abp.setting.get = function (name) {
        return abp.setting.values[name];
    };

    abp.setting.getBoolean = function (name) {
        var value = abp.setting.get(name);
        return value === true || value === 'true' || value === 'True';
    };

    abp.setting.getInt = function (name) {
        return parseInt(abp.setting.values[name], 10);
    };

    // Alias used by some ABP clients.
    abp.settings = abp.setting;

    /* FEATURES **************************************************/

    abp.features = abp.features || {};
    abp.features.values = abp.features.values || {};

    abp.features.getValue = function (name) {
        return abp.features.values[name];
    };

    abp.features.get = abp.features.getValue;

    abp.features.isEnabled = function (name) {
        var value = abp.features.getValue(name);
        return value === true || value === 'true' || value === 'True';
    };

    abp.globalFeatures = abp.globalFeatures || {};
    abp.globalFeatures.enabledFeatures = abp.globalFeatures.enabledFeatures || [];

    abp.globalFeatures.isEnabled = function (name) {
        return abp.globalFeatures.enabledFeatures.indexOf(name) >= 0;
    };

    /* APPLICATION CONFIGURATION ********************************/

    abp.setApplicationConfiguration = function (configuration) {
        if (!configuration) {
            return;
        }

        if (configuration.currentUser) {
            abp.currentUser = $.extend(true, {}, abp.currentUser, configuration.currentUser);
            abp.currentUser.roles = configuration.currentUser.roles || [];
        }

        if (configuration.currentTenant) {
            abp.currentTenant = $.extend(true, {}, abp.currentTenant, configuration.currentTenant);
        }

        if (configuration.multiTenancy) {
            abp.multiTenancy = $.extend(true, {}, abp.multiTenancy, configuration.multiTenancy);
        }

        if (configuration.setting && configuration.setting.values) {
            abp.setting.values = $.extend({}, configuration.setting.values);
        }

        if (configuration.features && configuration.features.values) {
            abp.features.values = $.extend({}, configuration.features.values);
        }

        if (configuration.globalFeatures && configuration.globalFeatures.enabledFeatures) {
            abp.globalFeatures.enabledFeatures = configuration.globalFeatures.enabledFeatures.slice();
        }

        if (configuration.auth && configuration.auth.grantedPolicies) {
            abp.auth.grantedPolicies = $.extend({}, configuration.auth.grantedPolicies);
        }

        if (configuration.clock) {
            abp.clock = $.extend({}, abp.clock, configuration.clock);
        }

        if (configuration.timing) {
            abp.timing = $.extend(true, {}, abp.timing, configuration.timing);
        }

        if (configuration.application) {
            abp.application = $.extend({}, abp.application, configuration.application);
        }
    };

    if (abp.configuration) {
        abp.setApplicationConfiguration(abp.configuration);
    }

    /* RESOURCE LOADER ******************************************/

    abp.ResourceLoader = abp.ResourceLoader || (function () {
        var loadedScripts = {};
        var loadingCallbacks = {};

        return {
            loadScript: function (url, callback) {
                if (loadedScripts[url]) {
                    if (callback) {
                        callback();
                    }
                    return;
                }

                if (loadingCallbacks[url]) {
                    if (callback) {
                        loadingCallbacks[url].push(callback);
                    }
                    return;
                }

                loadingCallbacks[url] = callback ? [callback] : [];

                var script = document.createElement('script');
                script.type = 'text/javascript';
                script.async = true;
                script.src = url;

                function complete() {
                    loadedScripts[url] = true;
                    var callbacks = loadingCallbacks[url] || [];
                    delete loadingCallbacks[url];
                    for (var i = 0; i < callbacks.length; i++) {
                        callbacks[i]();
                    }
                }

                script.onload = complete;
                script.onerror = function () {
                    delete loadingCallbacks[url];
                    abp.log.error('Could not load script: ' + url);
                };

                (document.getElementsByTagName('head')[0] || document.documentElement).appendChild(script);
            }
        };
    })();

})(jQuery);
