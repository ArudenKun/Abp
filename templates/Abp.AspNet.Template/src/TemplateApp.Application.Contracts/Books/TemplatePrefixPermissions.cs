namespace TemplateApp.Books;

public static class TemplatePrefixPermissions
{
    public const string GroupName = "TemplatePrefix";
    public const string BooksGroup = "Books";
    public const string AuthorsGroup = "Authors";

    public static class Books
    {
        public const string Default = GroupName + ".Books";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
    }

    public static class Authors
    {
        public const string Default = GroupName + ".Authors";
        public const string Create = Default + ".Create";
        public const string Edit = Default + ".Edit";
        public const string Delete = Default + ".Delete";
    }
}
