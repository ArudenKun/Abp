module.exports = {
    aliases: {
        "@node_modules": "./node_modules",
        "@libs": "./Content/libs"
    },
    clean: [
        "@libs/bootstrap",
        "@libs/font-awesome",
        "@libs/jquery",
        "@libs/signalr",
        "@libs/sweetalert2",
        "@libs/timeago",
        "@libs/datatables/*.js",
        "@libs/datatables/*.css",
        "!@libs/datatables/datatables-extensions.css"
    ],
    mappings: {
        "@node_modules/bootstrap/dist/css/bootstrap.min.css": "@libs/bootstrap/",
        "@node_modules/bootstrap/dist/js/bootstrap.bundle.min.js": "@libs/bootstrap/",

        "@node_modules/@fortawesome/fontawesome-free/css/all.min.css": "@libs/font-awesome/css/",
        "@node_modules/@fortawesome/fontawesome-free/webfonts/*": "@libs/font-awesome/webfonts/",

        "@node_modules/jquery/dist/jquery.min.js": "@libs/jquery/",
        "@node_modules/jquery-validation/dist/jquery.validate.min.js": "@libs/jquery/",
        "@node_modules/jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.min.js": "@libs/jquery/",

        "@node_modules/datatables.net/js/jquery.dataTables.min.js": "@libs/datatables/",
        "@node_modules/datatables.net-bs5/css/dataTables.bootstrap5.min.css": "@libs/datatables/",
        "@node_modules/datatables.net-bs5/js/dataTables.bootstrap5.min.js": "@libs/datatables/",
        "@node_modules/datatables.net-responsive/js/dataTables.responsive.min.js": "@libs/datatables/",
        "@node_modules/datatables.net-responsive-bs5/css/responsive.bootstrap5.min.css": "@libs/datatables/",

        "@node_modules/signalr/jquery.signalR.min.js": "@libs/signalr/",

        "@node_modules/sweetalert2/dist/sweetalert2.all.min.js": "@libs/sweetalert2/",
        "@node_modules/sweetalert2/dist/sweetalert2.min.css": "@libs/sweetalert2/",

        "@node_modules/timeago.js/dist/timeago.full.min.js": "@libs/timeago/"
    }
};
