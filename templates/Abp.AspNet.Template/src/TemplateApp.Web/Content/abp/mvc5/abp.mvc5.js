var abp = window.abp = window.abp || {};

(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    // MVC 5 compatibility additions layered on top of ABP core/jquery client files.
    if (abp.utils) {
        if (!abp.utils.isString) {
            abp.utils.isString = function (value) {
                return typeof value === 'string' || value instanceof String;
            };
        }

        if (!abp.utils.trim) {
            abp.utils.trim = function (str) {
                return str === undefined || str === null ? '' : String(str).replace(/^\s+|\s+$/g, '');
            };
        }

        if (!abp.utils.getQueryStringValue) {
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
        }

        // Upstream ABP MVC's ui-extensions.js uses abp.utils.common.LinkedList,
        // but @abp/core 11.0.1 no longer ships it. This is the MVC bridge for that
        // documented @abp/utils API.
        abp.utils.common = abp.utils.common || {};

        if (!abp.utils.common.LinkedList) {
            var deepEqual = function (a, b) {
                if (a === b) {
                    return true;
                }

                if (a === null || b === null || typeof a !== 'object' || typeof b !== 'object') {
                    return false;
                }

                if (Array.isArray(a) !== Array.isArray(b)) {
                    return false;
                }

                var keysA = Object.keys(a);
                var keysB = Object.keys(b);
                if (keysA.length !== keysB.length) {
                    return false;
                }

                for (var keyIndex = 0; keyIndex < keysA.length; keyIndex++) {
                    var key = keysA[keyIndex];
                    if (!Object.prototype.hasOwnProperty.call(b, key) || !deepEqual(a[key], b[key])) {
                        return false;
                    }
                }

                return true;
            };

            var ListNode = function (value) {
                this.value = value;
                this.next = undefined;
                this.previous = undefined;
            };

            var LinkedList = function () {
                this._first = undefined;
                this._last = undefined;
                this._size = 0;
            };

            Object.defineProperties(LinkedList.prototype, {
                head: {
                    get: function () { return this._first; },
                    configurable: true
                },
                tail: {
                    get: function () { return this._last; },
                    configurable: true
                },
                length: {
                    get: function () { return this._size; },
                    configurable: true
                }
            });

            LinkedList.prototype._attach = function (value, previousNode, nextNode) {
                if (!previousNode) {
                    return this.addHead(value);
                }

                if (!nextNode) {
                    return this.addTail(value);
                }

                var node = new ListNode(value);
                node.previous = previousNode;
                previousNode.next = node;
                node.next = nextNode;
                nextNode.previous = node;

                this._size++;
                return node;
            };

            LinkedList.prototype._attachMany = function (values, previousNode, nextNode) {
                if (!values.length) {
                    return [];
                }

                if (!previousNode) {
                    return this.addManyHead(values);
                }

                if (!nextNode) {
                    return this.addManyTail(values);
                }

                var list = new LinkedList();
                list.addManyTail(values);
                list._first.previous = previousNode;
                previousNode.next = list._first;
                list._last.next = nextNode;
                nextNode.previous = list._last;

                this._size += values.length;
                return list.toNodeArray();
            };

            LinkedList.prototype._detach = function (node) {
                if (!node.previous) {
                    return this.dropHead();
                }

                if (!node.next) {
                    return this.dropTail();
                }

                node.previous.next = node.next;
                node.next.previous = node.previous;
                this._size--;
                return node;
            };

            LinkedList.prototype.add = function (value) {
                var self = this;
                return {
                    after: function () { return self.addAfter.apply(self, [value].concat(Array.prototype.slice.call(arguments))); },
                    before: function () { return self.addBefore.apply(self, [value].concat(Array.prototype.slice.call(arguments))); },
                    byIndex: function (position) { return self.addByIndex(value, position); },
                    head: function () { return self.addHead(value); },
                    tail: function () { return self.addTail(value); }
                };
            };

            LinkedList.prototype.addMany = function (values) {
                var self = this;
                return {
                    after: function () { return self.addManyAfter.apply(self, [values].concat(Array.prototype.slice.call(arguments))); },
                    before: function () { return self.addManyBefore.apply(self, [values].concat(Array.prototype.slice.call(arguments))); },
                    byIndex: function (position) { return self.addManyByIndex(values, position); },
                    head: function () { return self.addManyHead(values); },
                    tail: function () { return self.addManyTail(values); }
                };
            };

            LinkedList.prototype.addAfter = function (value, previousValue, compareFn) {
                compareFn = compareFn || deepEqual;
                var previous = this.find(function (node) {
                    return compareFn(node.value, previousValue);
                });

                return previous ? this._attach(value, previous, previous.next) : this.addTail(value);
            };

            LinkedList.prototype.addBefore = function (value, nextValue, compareFn) {
                compareFn = compareFn || deepEqual;
                var next = this.find(function (node) {
                    return compareFn(node.value, nextValue);
                });

                return next ? this._attach(value, next.previous, next) : this.addHead(value);
            };

            LinkedList.prototype.addByIndex = function (value, position) {
                if (position < 0) {
                    position += this._size;
                } else if (position >= this._size) {
                    return this.addTail(value);
                }

                if (position <= 0) {
                    return this.addHead(value);
                }

                var next = this.get(position);
                return this._attach(value, next.previous, next);
            };

            LinkedList.prototype.addHead = function (value) {
                var node = new ListNode(value);
                node.next = this._first;

                if (this._first) {
                    this._first.previous = node;
                } else {
                    this._last = node;
                }

                this._first = node;
                this._size++;
                return node;
            };

            LinkedList.prototype.addTail = function (value) {
                var node = new ListNode(value);

                if (this._first) {
                    node.previous = this._last;
                    this._last.next = node;
                    this._last = node;
                } else {
                    this._first = node;
                    this._last = node;
                }

                this._size++;
                return node;
            };

            LinkedList.prototype.addManyAfter = function (values, previousValue, compareFn) {
                compareFn = compareFn || deepEqual;
                var previous = this.find(function (node) {
                    return compareFn(node.value, previousValue);
                });

                return previous ? this._attachMany(values, previous, previous.next) : this.addManyTail(values);
            };

            LinkedList.prototype.addManyBefore = function (values, nextValue, compareFn) {
                compareFn = compareFn || deepEqual;
                var next = this.find(function (node) {
                    return compareFn(node.value, nextValue);
                });

                return next ? this._attachMany(values, next.previous, next) : this.addManyHead(values);
            };

            LinkedList.prototype.addManyByIndex = function (values, position) {
                if (position < 0) {
                    position += this._size;
                }

                if (position <= 0) {
                    return this.addManyHead(values);
                }

                if (position >= this._size) {
                    return this.addManyTail(values);
                }

                var next = this.get(position);
                return this._attachMany(values, next.previous, next);
            };

            LinkedList.prototype.addManyHead = function (values) {
                var self = this;
                return values.reduceRight(function (nodes, value) {
                    nodes.unshift(self.addHead(value));
                    return nodes;
                }, []);
            };

            LinkedList.prototype.addManyTail = function (values) {
                var self = this;
                return values.map(function (value) {
                    return self.addTail(value);
                });
            };

            LinkedList.prototype.drop = function () {
                var self = this;
                return {
                    byIndex: function (position) { return self.dropByIndex(position); },
                    byValue: function () { return self.dropByValue.apply(self, Array.prototype.slice.call(arguments)); },
                    byValueAll: function () { return self.dropByValueAll.apply(self, Array.prototype.slice.call(arguments)); },
                    head: function () { return self.dropHead(); },
                    tail: function () { return self.dropTail(); }
                };
            };

            LinkedList.prototype.dropMany = function (count) {
                var self = this;
                return {
                    byIndex: function (position) { return self.dropManyByIndex(count, position); },
                    head: function () { return self.dropManyHead(count); },
                    tail: function () { return self.dropManyTail(count); }
                };
            };

            LinkedList.prototype.dropByIndex = function (position) {
                if (position < 0) {
                    position += this._size;
                }

                var current = this.get(position);
                return current ? this._detach(current) : undefined;
            };

            LinkedList.prototype.dropByValue = function (value, compareFn) {
                compareFn = compareFn || deepEqual;
                var position = this.findIndex(function (node) {
                    return compareFn(node.value, value);
                });

                return position < 0 ? undefined : this.dropByIndex(position);
            };

            LinkedList.prototype.dropByValueAll = function (value, compareFn) {
                compareFn = compareFn || deepEqual;
                var dropped = [];

                for (var current = this._first, position = 0; current; position++, current = current.next) {
                    if (compareFn(current.value, value)) {
                        dropped.push(this.dropByIndex(position - dropped.length));
                    }
                }

                return dropped;
            };

            LinkedList.prototype.dropHead = function () {
                var head = this._first;
                if (head) {
                    this._first = head.next;
                    if (this._first) {
                        this._first.previous = undefined;
                    } else {
                        this._last = undefined;
                    }

                    this._size--;
                    return head;
                }

                return undefined;
            };

            LinkedList.prototype.dropTail = function () {
                var tail = this._last;
                if (tail) {
                    this._last = tail.previous;
                    if (this._last) {
                        this._last.next = undefined;
                    } else {
                        this._first = undefined;
                    }

                    this._size--;
                    return tail;
                }

                return undefined;
            };

            LinkedList.prototype.dropManyByIndex = function (count, position) {
                if (count <= 0) {
                    return [];
                }

                if (position < 0) {
                    position = Math.max(position + this._size, 0);
                } else if (position >= this._size) {
                    return [];
                }

                count = Math.min(count, this._size - position);
                var dropped = [];
                while (count--) {
                    dropped.push(this._detach(this.get(position)));
                }

                return dropped;
            };

            LinkedList.prototype.dropManyHead = function (count) {
                if (count <= 0) {
                    return [];
                }

                count = Math.min(count, this._size);
                var dropped = [];
                while (count--) {
                    dropped.unshift(this.dropHead());
                }

                return dropped;
            };

            LinkedList.prototype.dropManyTail = function (count) {
                if (count <= 0) {
                    return [];
                }

                count = Math.min(count, this._size);
                var dropped = [];
                while (count--) {
                    dropped.push(this.dropTail());
                }

                return dropped;
            };

            LinkedList.prototype.find = function (predicate) {
                for (var current = this._first, position = 0; current; position++, current = current.next) {
                    if (predicate(current, position, this)) {
                        return current;
                    }
                }

                return undefined;
            };

            LinkedList.prototype.findIndex = function (predicate) {
                for (var current = this._first, position = 0; current; position++, current = current.next) {
                    if (predicate(current, position, this)) {
                        return position;
                    }
                }

                return -1;
            };

            LinkedList.prototype.forEach = function (iteratorFn) {
                for (var node = this._first, position = 0; node; position++, node = node.next) {
                    iteratorFn(node, position, this);
                }
            };

            LinkedList.prototype.get = function (position) {
                return this.find(function (_, index) {
                    return position === index;
                });
            };

            LinkedList.prototype.indexOf = function (value, compareFn) {
                compareFn = compareFn || deepEqual;
                return this.findIndex(function (node) {
                    return compareFn(node.value, value);
                });
            };

            LinkedList.prototype.toArray = function () {
                var array = [];
                this.forEach(function (node) {
                    array.push(node.value);
                });
                return array;
            };

            LinkedList.prototype.toNodeArray = function () {
                var array = [];
                this.forEach(function (node) {
                    array.push(node);
                });
                return array;
            };

            LinkedList.prototype.toString = function (mapperFn) {
                mapperFn = mapperFn || JSON.stringify;
                return this.toArray().map(function (value) {
                    return mapperFn(value);
                }).join(' <-> ');
            };

            LinkedList.prototype[Symbol.iterator] = function* () {
                for (var node = this._first; node; node = node.next) {
                    yield node.value;
                }
            };

            abp.utils.common.ListNode = ListNode;
            abp.utils.common.LinkedList = LinkedList;
        }
    }

    if (abp.event && !abp.event.once) {
        abp.event.once = function (eventName, handler) {
            var wrapper = function () {
                abp.event.off(eventName, wrapper);
                return handler.apply(this, arguments);
            };
            abp.event.on(eventName, wrapper);
        };
    }

    if (abp.localization) {
        if (!abp.localization.getSource) {
            abp.localization.getSource = function (sourceName) {
                return function (key) {
                    var args = Array.prototype.slice.call(arguments, 0);
                    args.splice(1, 0, sourceName);
                    return abp.localization.localize.apply(this, args);
                };
            };
        }

        if (!abp.localization.isCurrentCulture) {
            abp.localization.isCurrentCulture = function (name) {
                return abp.localization.currentCulture &&
                    abp.localization.currentCulture.name &&
                    abp.localization.currentCulture.name.indexOf(name) === 0;
            };
        }

        if (!abp.localization.abpWeb) {
            abp.localization.abpWeb = abp.localization.getResource('AbpWeb');
        }

        if (!abp.localization.abpUi) {
            abp.localization.abpUi = abp.localization.getResource('AbpUi');
        }
    }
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

    /* TIMING / APPLICATION *************************************/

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

    abp.auth.isAnyGranted = function () {
        for (var i = 0; i < arguments.length; i++) {
            var names = arguments[i];
            if (Object.prototype.toString.call(names) === '[object Array]') {
                for (var j = 0; j < names.length; j++) {
                    if (abp.auth.isGranted(names[j])) {
                        return true;
                    }
                }
            } else if (abp.auth.isGranted(names)) {
                return true;
            }
        }

        return false;
    };

    abp.auth.areAllGranted = function () {
        for (var i = 0; i < arguments.length; i++) {
            var names = arguments[i];
            if (Object.prototype.toString.call(names) === '[object Array]') {
                for (var j = 0; j < names.length; j++) {
                    if (!abp.auth.isGranted(names[j])) {
                        return false;
                    }
                }
            } else if (!abp.auth.isGranted(names)) {
                return false;
            }
        }

        return true;
    };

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

        if (configuration.objectExtensions) {
            abp.objectExtensions.modules = configuration.objectExtensions.modules || {};
            abp.objectExtensions.enums = configuration.objectExtensions.enums || {};
        }

        if (abp.event) {
            abp.event.trigger('abp.configurationInitialized');
        }
    };

    /* OBJECT EXTENSIONS *****************************************/

    abp.objectExtensions = abp.objectExtensions || {
        modules: {},
        enums: {}
    };

    abp.objectExtensions.getModule = function (moduleName) {
        return this.modules ? this.modules[moduleName] : null;
    };

    abp.objectExtensions.getEntity = function (moduleName, entityName) {
        var module = this.getModule(moduleName);
        return module && module.entities ? module.entities[entityName] : null;
    };

    abp.objectExtensions.getProperty = function (moduleName, entityName, propertyName) {
        var entity = this.getEntity(moduleName, entityName);
        return entity && entity.properties ? entity.properties[propertyName] : null;
    };

    abp.objectExtensions.convertValue = function (property, rawValue) {
        if (rawValue === undefined || rawValue === null || rawValue === '') {
            return rawValue === '' ? null : rawValue;
        }

        var type = property && property.type ? String(property.type) : '';
        var typeSimple = property && property.typeSimple ? String(property.typeSimple).toLowerCase() : '';

        if (typeSimple === 'boolean' || /(^|\.|:)Boolean(\?)?$/.test(type)) {
            return rawValue === true ||
                String(rawValue).toLowerCase() === 'true' ||
                String(rawValue) === '1' ||
                String(rawValue).toLowerCase() === 'on';
        }

        if (typeSimple === 'enum' || /Int|Decimal|Double|Single|Byte|Int16|Int32|Int64|SByte|UInt/.test(type)) {
            if (typeSimple === 'enum') {
                return rawValue;
            }

            var numberValue = Number(rawValue);
            return isNaN(numberValue) ? rawValue : numberValue;
        }

        return rawValue;
    };

    abp.objectExtensions.serializeForm = function ($form, moduleName, entityName) {
        var result = {};
        if (!$form || !$form.length) {
            return result;
        }

        var checkboxNames = {};
        $form.find(':input[name^="ExtraProperties["]').each(function () {
            if ($(this).is(':checkbox')) {
                var checkboxName = this.name;
                var match = /^ExtraProperties\[([^\]]+)\]$/.exec(checkboxName);
                if (match) {
                    checkboxNames[checkboxName] = true;
                    result[match[1]] = $(this).is(':checked');
                }
            }
        });

        $form.find(':input[name^="ExtraProperties["]').each(function () {
            if ($(this).is(':checkbox')) {
                return;
            }

            if (this.type === 'hidden' && checkboxNames[this.name]) {
                return;
            }

            if (this.disabled) {
                return;
            }

            var match = /^ExtraProperties\[([^\]]+)\]$/.exec(this.name);
            if (!match) {
                return;
            }

            var propertyName = match[1];
            var property = abp.objectExtensions.getProperty(moduleName, entityName, propertyName);
            result[propertyName] = abp.objectExtensions.convertValue(property, $(this).val());
        });

        return result;
    };

    if (abp.configuration) {
        abp.setApplicationConfiguration(abp.configuration);
    }

})(jQuery);
