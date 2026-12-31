var abp = window.abp = window.abp || {};

(function ($) {
    'use strict';

    if (!$) {
        return;
    }

    abp.dom = abp.dom || {};
    abp.dom.initializers = abp.dom.initializers || {};

    var nodeAddedCallbacks = [];
    var nodeRemovedCallbacks = [];

    function findWithSelf($root, selector) {
        if (! $root || !$root.length) {
            return $();
        }

        if ($.fn.findWithSelf) {
            return $root.findWithSelf(selector);
        }

        return $root.filter(selector).add($root.find(selector));
    }

    abp.dom.onNodeAdded = function (callback) {
        if (typeof callback === 'function') {
            nodeAddedCallbacks.push(callback);
        }
    };

    abp.dom.onNodeRemoved = function (callback) {
        if (typeof callback === 'function') {
            nodeRemovedCallbacks.push(callback);
        }
    };

    abp.dom.initializers.initializeForms = function ($forms, validate) {
        if (!$forms || !$forms.length) {
            return;
        }

        $forms.each(function () {
            var $form = $(this);
            if ($form.data('abp-form-initialized')) {
                return;
            }
            $form.data('abp-form-initialized', true);

            if (validate === true && $.validator && $.validator.unobtrusive) {
                $.validator.unobtrusive.parse($form);
            }

            var confirmText = $form.attr('data-confirm');
            if (confirmText) {
                $form.on('submit', function (e) {
                    if (!$form.data('abp-confirmed')) {
                        e.preventDefault();
                        abp.message.confirm(confirmText).done(function (accepted) {
                            if (accepted) {
                                $form.data('abp-confirmed', true);
                                $form.trigger('submit');
                                $form.data('abp-confirmed', false);
                            }
                        });
                    }
                });
            }

            var ajaxFormAttr = $form.attr('data-ajax-form');
            var ajaxFormLegacyAttr = $form.attr('data-ajaxForm');
            if (ajaxFormAttr === 'true' || ajaxFormLegacyAttr === 'true') {
                $form.abpAjaxForm();
            }
        });
    };

    abp.dom.initializers.initializeScript = function ($el) {
        if (!$el || !$el.length) {
            return;
        }

        $el.findWithSelf('[data-script-class]').each(function () {
            var $element = $(this);
            var scriptClassName = $element.attr('data-script-class');
            if (!scriptClassName) {
                return;
            }

            var parts = scriptClassName.split('.');
            var scriptClass = window;
            for (var i = 0; i < parts.length; i++) {
                scriptClass = scriptClass ? scriptClass[parts[i]] : null;
            }

            if (typeof scriptClass !== 'function') {
                abp.log.warn('Could not find script class: ' + scriptClassName);
                return;
            }

            var scriptObject = new scriptClass();
            $element.data('abp-script-object', scriptObject);

            if (scriptObject.initDom) {
                scriptObject.initDom($element);
            }
        });
    };

    abp.dom.initializers.initializeToolTips = function ($tooltips) {
        if (!window.bootstrap || !window.bootstrap.Tooltip) {
            return;
        }

        $tooltips.each(function () {
            if (!window.bootstrap.Tooltip.getInstance(this)) {
                new window.bootstrap.Tooltip(this, { container: 'body' });
            }
        });
    };

    abp.dom.initializers.initializePopovers = function ($popovers) {
        if (!window.bootstrap || !window.bootstrap.Popover) {
            return;
        }

        $popovers.each(function () {
            if (!window.bootstrap.Popover.getInstance(this)) {
                new window.bootstrap.Popover(this, { container: 'body' });
            }
        });
    };

    abp.dom.initializers.initializeTimeAgos = function ($timeagos) {
        if (!window.abp || !abp.timeago || !abp.timeago.render || !$timeagos || !$timeagos.length) {
            return;
        }

        abp.timeago.render($timeagos.toArray());
    };

    function initializeAddedNodes($node) {
        if (!$node || !$node.length) {
            return;
        }

        if (window.bootstrap) {
            abp.dom.initializers.initializeToolTips(findWithSelf($node, '[data-bs-toggle="tooltip"]'));
            abp.dom.initializers.initializePopovers(findWithSelf($node, '[data-bs-toggle="popover"]'));
        }

        abp.dom.initializers.initializeTimeAgos(findWithSelf($node, '.timeago'));
        abp.dom.initializers.initializeForms(findWithSelf($node, 'form'));
        abp.dom.initializers.initializeScript($node);

        for (var i = 0; i < nodeAddedCallbacks.length; i++) {
            try {
                nodeAddedCallbacks[i]({ $el: $node });
            } catch (error) {
                abp.log.error('Error in abp.dom.onNodeAdded callback', error);
            }
        }
    }

    abp.dom.initialize = function ($node) {
        initializeAddedNodes($node && $node.length ? $node : $(document.body));
    };

    abp.dom.onNodeRemoved(function (args) {
        if (!window.abp || !abp.timeago || !abp.timeago.cancel) {
            return;
        }

        abp.timeago.cancel(args.$el.findWithSelf('[timeago-id]').toArray());
    });

    if (typeof window.MutationObserver !== 'undefined') {
        $(function () {
            var target = document.body || document.documentElement;
            if (!target) {
                return;
            }

            var observer = new window.MutationObserver(function (mutations) {
                for (var m = 0; m < mutations.length; m++) {
                    var mutation = mutations[m];

                    if (mutation.addedNodes && mutation.addedNodes.length) {
                        var $added = $();
                        for (var i = 0; i < mutation.addedNodes.length; i++) {
                            var node = mutation.addedNodes[i];
                            if (node.nodeType === 1) {
                                $added = $added.add(node);
                            }
                        }

                        if ($added.length) {
                            initializeAddedNodes($added);
                        }
                    }

                    if (mutation.removedNodes && mutation.removedNodes.length) {
                        var $removed = $();
                        for (var r = 0; r < mutation.removedNodes.length; r++) {
                            var removedNode = mutation.removedNodes[r];
                            if (removedNode.nodeType === 1) {
                                $removed = $removed.add(removedNode);
                            }
                        }

                        if ($removed.length) {
                            for (var c = 0; c < nodeRemovedCallbacks.length; c++) {
                                try {
                                    nodeRemovedCallbacks[c]({ $el: $removed });
                                } catch (error) {
                                    abp.log.error('Error in abp.dom.onNodeRemoved callback', error);
                                }
                            }
                        }
                    }
                }
            });

            observer.observe(target, { childList: true, subtree: true });

            // Initialize elements already present in the initial DOM.
            initializeAddedNodes($(target));
        });
    }

})(jQuery);
