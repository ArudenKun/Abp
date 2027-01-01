(function ($) {
    abp.widgets = abp.widgets || {};

    abp.widgets.SampleBookCount = function ($widget) {
        var api = {};

        api.init = function (filters) {
            $widget.find('.sample-book-count-widget').attr('data-widget-initialized', 'true');
        };

        return api;
    };
})(jQuery);
