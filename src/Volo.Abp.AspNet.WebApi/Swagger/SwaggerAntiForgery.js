(function () {
    var token = null;
    var tokenPromise = null;
    var unsafeMethods = { POST: true, PUT: true, PATCH: true, DELETE: true };

    function isUnsafe(method) {
        return unsafeMethods[String(method || 'GET').toUpperCase()] === true;
    }

    function getCookie(name) {
        var cookies = document.cookie ? document.cookie.split(';') : [];
        for (var i = 0; i < cookies.length; i++) {
            var cookie = cookies[i];
            var separatorIndex = cookie.indexOf('=');
            if (separatorIndex < 0) {
                continue;
            }

            var cookieName = cookie.substring(0, separatorIndex).trim();
            if (cookieName === name) {
                var value = cookie.substring(separatorIndex + 1).trim();
                try {
                    return decodeURIComponent(value);
                } catch (e) {
                    return value;
                }
            }
        }

        return null;
    }

    function loadToken() {
        var cookieToken = getCookie('XSRF-TOKEN');
        if (cookieToken) {
            token = cookieToken;
            return Promise.resolve(token);
        }

        if (token) {
            return Promise.resolve(token);
        }

        if (tokenPromise) {
            return tokenPromise;
        }

        // Swagger UI is served at /swagger/ui/index, so "../../" resolves to the application root.
        tokenPromise = fetch('../../', { credentials: 'same-origin' })
            .then(function (response) { return response.text(); })
            .then(function (html) {
                var doc = new DOMParser().parseFromString(html, 'text/html');
                var input = doc.querySelector('input[name="__RequestVerificationToken"]');
                if (input && input.value) {
                    token = input.value;
                }
                return token;
            })
            .catch(function () { return null; });

        return tokenPromise;
    }

    function applyHeader(headers) {
        if (!token) {
            return headers;
        }

        if (headers instanceof Headers) {
            headers.set('RequestVerificationToken', token);
            return headers;
        }

        if (Array.isArray(headers)) {
            headers.push(['RequestVerificationToken', token]);
            return headers;
        }

        var result = Object.assign({}, headers || {});
        result.RequestVerificationToken = token;
        return result;
    }

    var originalFetch = window.fetch;
    if (originalFetch) {
        window.fetch = function (input, init) {
            var requestInit = init ? Object.assign({}, init) : {};
            var method = requestInit.method || (input && input.method) || 'GET';
            if (!isUnsafe(method)) {
                return originalFetch.apply(window, arguments);
            }

            return loadToken().then(function () {
                requestInit.headers = applyHeader(requestInit.headers);
                return originalFetch.call(window, input, requestInit);
            });
        };
    }

    var originalOpen = XMLHttpRequest.prototype.open;
    var originalSend = XMLHttpRequest.prototype.send;
    var originalSetRequestHeader = XMLHttpRequest.prototype.setRequestHeader;

    XMLHttpRequest.prototype.open = function (method) {
        this.__abpMethod = method;
        return originalOpen.apply(this, arguments);
    };

    XMLHttpRequest.prototype.send = function (body) {
        var xhr = this;
        if (!isUnsafe(xhr.__abpMethod)) {
            return originalSend.call(xhr, body);
        }

        return loadToken().then(function () {
            if (token) {
                try {
                    originalSetRequestHeader.call(xhr, 'RequestVerificationToken', token);
                } catch (e) {
                    // Ignore header errors; the request may already have been sent.
                }
            }
            originalSend.call(xhr, body);
        });
    };
})();
