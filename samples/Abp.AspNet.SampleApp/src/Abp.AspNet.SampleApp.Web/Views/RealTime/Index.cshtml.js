(function ($) {
    'use strict';

    $(function () {
        var $state = $('#RealtimeConnectionState');
        var $notifications = $('#RealtimeNotifications');
        var clientsUrl = $('#RealTimePage').data('clientsUrl');

        function formatUtc(value) {
            var date = new Date(value);
            if (isNaN(date.getTime())) {
                return value || '';
            }
            return date.toISOString().replace('T', ' ').substring(0, 19);
        }

        function renderClients(data) {
            var items = (data && data.items) || [];
            $('#OnlineClientsCount').text(items.length);

            var $container = $('#OnlineClientsContainer');
            $container.empty();

            if (items.length === 0) {
                $container.append(
                    $('<div class="alert alert-info mb-0"></div>').text(
                        'No online clients yet. Open a browser tab on this page and the list updates automatically.'
                    )
                );
                return;
            }

            var $table = $('<table id="OnlineClientsTable" class="table table-sm table-striped mb-0"></table>');
            $table.append(
                $('<thead><tr><th>Connection</th><th>User</th><th>IP</th><th>Connected (UTC)</th></tr></thead>')
            );
            var $tbody = $('<tbody></tbody>');

            items.forEach(function (client) {
                var connectionId = client.connectionId || '';
                var shortId = connectionId.length > 12
                    ? connectionId.substring(0, 12) + '...'
                    : connectionId;

                var $row = $('<tr></tr>');
                $('<td></td>').attr('title', connectionId).text(shortId).appendTo($row);
                $('<td></td>').text(client.userId || 'anonymous').appendTo($row);
                $('<td></td>').text(client.ipAddress || '-').appendTo($row);
                var $connectedAt = $('<td></td>');
                $('<time class="timeago"></time>')
                    .attr('datetime', client.connectTime || '')
                    .text(formatUtc(client.connectTime))
                    .appendTo($connectedAt);
                $connectedAt.appendTo($row);
                $tbody.append($row);
            });

            $table.append($tbody);
            $container.append($table);
        }

        function refreshOnlineClients() {
            $.getJSON(clientsUrl)
                .done(renderClients)
                .fail(function (error) {
                    console.error('Could not refresh online clients:', error);
                });
        }

        refreshOnlineClients();
        window.setInterval(refreshOnlineClients, 3000);

        if (!$.hubConnection) {
            $state.text('SignalR client not loaded').removeClass('bg-secondary').addClass('bg-danger');
            return;
        }

        var connection = $.hubConnection();
        var commonHub = connection.createHubProxy('abpCommonHub');

        commonHub.on('getNotification', function (notification) {
            var data = notification && notification.data;
            var message = data && data.message ? data.message : (notification && notification.notificationName) || 'Notification received';
            var $alert = $('<div class="alert alert-info alert-dismissible fade show" role="alert"></div>');
            $alert.append($('<strong></strong>').text((notification && notification.notificationName) || 'Notification'));
            $alert.append(document.createTextNode(' ' + message));
            $alert.append('<button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>');
            $notifications.prepend($alert);

            if (window.abp && abp.notify) {
                abp.notify.info(message);
            }
        });

        connection.disconnected(function () {
            $state.text('Disconnected').removeClass('bg-secondary bg-success').addClass('bg-danger');
        });

        connection.start().done(function () {
            $state.text('Connected').removeClass('bg-secondary bg-danger').addClass('bg-success');
            commonHub.invoke('register');
            refreshOnlineClients();
        }).fail(function (error) {
            $state.text('Connection failed').removeClass('bg-secondary bg-success').addClass('bg-danger');
            console.error('SignalR connection failed:', error);
        });

        $(window).on('beforeunload', function () {
            try {
                connection.stop();
            } catch (e) {
                // Ignore errors while the page is unloading.
            }
        });
    });

})(jQuery);
