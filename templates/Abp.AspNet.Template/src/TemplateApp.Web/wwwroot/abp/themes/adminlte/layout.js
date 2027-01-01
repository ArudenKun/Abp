$(function () {
    var menu = document.querySelector('.sidebar-menu');
    if (!menu) {
        return;
    }

    var currentPath = window.location.pathname.toLowerCase();
    var appPath = window.abp && window.abp.appPath ? String(window.abp.appPath) : '/';
    var storageKey = 'abp.adminlte.sidebar.menuState:' + appPath.toLowerCase();

    function getDirectChildByClass(element, className) {
        for (var i = 0; i < element.children.length; i++) {
            if (element.children[i].classList.contains(className)) {
                return element.children[i];
            }
        }
        return null;
    }

    function getGroupTree(group) {
        return getDirectChildByClass(group, 'nav-treeview');
    }

    function getGroupLink(group) {
        return getDirectChildByClass(group, 'nav-link');
    }

    var groups = Array.prototype.slice.call(menu.querySelectorAll('.nav-item')).filter(function (item) {
        return !!getGroupTree(item);
    });

    var knownStates = {};

    function getGroupKey(group) {
        var key = group.getAttribute('data-menu-key');
        if (key) {
            return key;
        }

        if (group.id) {
            return group.id;
        }

        var link = getGroupLink(group);
        return link ? (link.getAttribute('href') || '') : '';
    }

    function readState() {
        try {
            var raw = window.localStorage.getItem(storageKey);
            if (!raw) {
                return {};
            }

            var parsed = JSON.parse(raw);
            return parsed && typeof parsed === 'object' ? parsed : {};
        } catch (e) {
            return {};
        }
    }

    function writeState(state) {
        try {
            window.localStorage.setItem(storageKey, JSON.stringify(state));
        } catch (e) {
            // Ignore storage failures (private mode, quota, etc.).
        }
    }

    function applyGroupState(group, open) {
        var tree = getGroupTree(group);
        if (!tree) {
            return;
        }

        group.classList.toggle('menu-open', open);
        tree.style.display = open ? 'block' : 'none';

        var link = getGroupLink(group);
        if (link) {
            link.setAttribute('aria-expanded', open ? 'true' : 'false');
        }
    }

    function markActiveLinks() {
        var links = menu.querySelectorAll('a.nav-link');
        for (var i = 0; i < links.length; i++) {
            var link = links[i];
            var href = link.getAttribute('href');
            if (!href || href === '#' || href.charAt(0) !== '/') {
                continue;
            }

            var linkPath = href.split('?')[0].toLowerCase();
            if (currentPath === linkPath || (linkPath !== '/' && currentPath.indexOf(linkPath + '/') === 0)) {
                link.classList.add('active');

                var parent = link.parentElement;
                while (parent && parent !== menu) {
                    if (parent.classList.contains('nav-item')) {
                        parent.classList.add('menu-open');
                        var parentLink = getGroupLink(parent);
                        if (parentLink) {
                            parentLink.classList.add('active');
                        }
                    }

                    parent = parent.parentElement;
                }
            }
        }
    }

    function restoreStoredState() {
        var state = readState();
        groups.forEach(function (group) {
            var key = getGroupKey(group);
            if (key && Object.prototype.hasOwnProperty.call(state, key)) {
                applyGroupState(group, !!state[key]);
            }
        });
    }

    function rememberCurrentStates() {
        groups.forEach(function (group) {
            var key = getGroupKey(group);
            if (key) {
                knownStates[key] = group.classList.contains('menu-open');
            }
        });
    }

    function saveChangedGroupStates() {
        var state = readState();
        var changed = false;

        groups.forEach(function (group) {
            var key = getGroupKey(group);
            if (!key) {
                return;
            }

            var isOpen = group.classList.contains('menu-open');
            if (Object.prototype.hasOwnProperty.call(knownStates, key) && knownStates[key] !== isOpen) {
                state[key] = isOpen;
                knownStates[key] = isOpen;
                changed = true;
            } else if (!Object.prototype.hasOwnProperty.call(knownStates, key)) {
                knownStates[key] = isOpen;
            }
        });

        if (changed) {
            writeState(state);
        }
    }

    markActiveLinks();
    restoreStoredState();
    rememberCurrentStates();

    groups.forEach(function (group) {
        var key = getGroupKey(group);
        if (!key) {
            return;
        }

        group.addEventListener('expanded.lte.treeview', saveChangedGroupStates);
        group.addEventListener('collapsed.lte.treeview', saveChangedGroupStates);

        var link = getGroupLink(group);
        if (link) {
            link.addEventListener('click', function () {
                window.setTimeout(saveChangedGroupStates, 0);
            });
        }
    });
});
