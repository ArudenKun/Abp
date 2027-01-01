module.exports = {
    aliases: {
        "@node_modules": "./node_modules",
        "@libs": "./Content/libs",
        "@content": "./Content"
    },
    clean: [
        "@libs/bootstrap",
        "@libs/font-awesome",
        "@libs/admin-lte",
        "@libs/bootstrap-icons",
        "@libs/jquery",
        "@libs/signalr",
        "@libs/sweetalert2",
        "@libs/timeago",
        "@libs/select2",
        "@libs/bootstrap-datepicker",
        "@libs/bootstrap-daterangepicker",
        "@libs/moment",
        "@libs/luxon",
        "@libs/lodash",
        "@libs/swiper",
        "@libs/datatables",
        "@content/abp/core",
        "@content/abp/jquery",
        "@content/abp/jquery-validation",
        "@content/abp/jquery-validation-unobtrusive",
        "@content/abp/timeago",
        "@content/abp/luxon",
        "@content/abp/bootstrap",
        "@content/abp/bootstrap-datepicker",
        "@content/abp/bootstrap-daterangepicker",
    ],
    mappings: {
        "@node_modules/bootstrap/dist/css/bootstrap.min.css": "@libs/bootstrap/",
        "@node_modules/bootstrap/dist/js/bootstrap.bundle.min.js": "@libs/bootstrap/",

        "@node_modules/@fortawesome/fontawesome-free/css/all.min.css": "@libs/font-awesome/css/",
        "@node_modules/@fortawesome/fontawesome-free/webfonts/*": "@libs/font-awesome/webfonts/",

        "@node_modules/admin-lte/dist/css/adminlte.min.css": "@libs/admin-lte/css/",
        "@node_modules/admin-lte/dist/js/adminlte.min.js": "@libs/admin-lte/js/",
        "@node_modules/admin-lte/dist/assets/*": "@libs/admin-lte/assets/",

        "@node_modules/bootstrap-icons/font/bootstrap-icons.min.css": "@libs/bootstrap-icons/font/",
        "@node_modules/bootstrap-icons/font/fonts/*": "@libs/bootstrap-icons/font/fonts/",

        "@node_modules/jquery/dist/jquery.min.js": "@libs/jquery/",
        "@node_modules/jquery-validation/dist/jquery.validate.min.js": "@libs/jquery/",

        "@node_modules/datatables.net/js/dataTables.min.js": "@libs/datatables/",
        "@node_modules/datatables.net-bs5/css/dataTables.bootstrap5.min.css": "@libs/datatables/",
        "@node_modules/datatables.net-bs5/js/dataTables.bootstrap5.min.js": "@libs/datatables/",
        "@node_modules/datatables.net-responsive/js/dataTables.responsive.min.js": "@libs/datatables/",
        "@node_modules/datatables.net-responsive-bs5/js/responsive.bootstrap5.min.js": "@libs/datatables/",
        "@node_modules/datatables.net-responsive-bs5/css/responsive.bootstrap5.min.css": "@libs/datatables/",

        "@node_modules/signalr/jquery.signalR.min.js": "@libs/signalr/",

        "@node_modules/sweetalert2/dist/sweetalert2.all.min.js": "@libs/sweetalert2/",
        "@node_modules/sweetalert2/dist/sweetalert2.min.css": "@libs/sweetalert2/",

        "@node_modules/timeago.js/dist/timeago.full.min.js": "@libs/timeago/",

        "@node_modules/select2/dist/css/select2.min.css": "@libs/select2/css/",
        "@node_modules/select2/dist/js/select2.min.js": "@libs/select2/js/",
        "@node_modules/select2/dist/js/select2.full.min.js": "@libs/select2/js/",
        "@node_modules/select2/dist/js/i18n/*.js": "@libs/select2/js/i18n/",
        "@node_modules/select2-bootstrap-5-theme/dist/select2-bootstrap-5-theme.min.css": "@libs/select2/css/",

        "@node_modules/bootstrap-datepicker/dist/css/bootstrap-datepicker3.min.css": "@libs/bootstrap-datepicker/",
        "@node_modules/bootstrap-datepicker/dist/locales/*.js": "@libs/bootstrap-datepicker/locales/",

        "@node_modules/moment/min/moment.min.js": "@libs/moment/",
        "@node_modules/luxon/build/global/luxon.min.js": "@libs/luxon/",
        "@node_modules/lodash/lodash.min.js": "@libs/lodash/",

        // ABP-provided client files. MVC 5 compatibility/glue lives in Content/abp/mvc5 and is not managed by Gulp.
        "@node_modules/@abp/core/src/*": "@content/abp/core/",
        "@node_modules/@abp/jquery/src/*.*": "@content/abp/jquery/",
        "@node_modules/@abp/jquery-validation/src/*.*": "@content/abp/jquery-validation/",
        "@node_modules/@abp/jquery-validation-unobtrusive/src/jquery.validate.unobtrusive.js": "@content/abp/jquery-validation-unobtrusive/",
        "@node_modules/@abp/timeago/src/*.*": "@content/abp/timeago/",
        "@node_modules/@abp/luxon/src/*.*": "@content/abp/luxon/",
        "@node_modules/@abp/bootstrap/src/*.*": "@content/abp/bootstrap/",
        "@node_modules/@abp/bootstrap-datepicker/src/bootstrap-datepicker.js": "@content/abp/bootstrap-datepicker/",
        "@node_modules/@abp/bootstrap-daterangepicker/src/daterangepicker.js": "@content/abp/bootstrap-daterangepicker/",
        "@node_modules/@abp/bootstrap-daterangepicker/src/daterangepicker.css": "@content/abp/bootstrap-daterangepicker/",
        "@node_modules/swiper/swiper-bundle.min.js*": "@libs/swiper/",
        "@node_modules/swiper/swiper-bundle.min.css": "@libs/swiper/"
    }
};
