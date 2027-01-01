(function ($) {
    abp.widgets = abp.widgets || {};

    abp.widgets.TemplatePrefixHome = function ($widget) {
        var api = {};

        api.init = function (filters) {
            $widget.find('.template-home-widget-card').attr('data-widget-initialized', 'true');
        };

        return api;
    };
})(jQuery);
