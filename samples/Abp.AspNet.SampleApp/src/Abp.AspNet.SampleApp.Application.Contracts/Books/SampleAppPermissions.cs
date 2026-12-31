namespace Abp.AspNet.SampleApp.Books;

public static class SampleAppPermissions
{
    public const string BooksGroup = "Books";
    public const string AuthorsGroup = "Authors";

    public static class Books
    {
        public const string Default = "SampleApp.Books";
        public const string Create = Default + ".Create";
        public const string Update = Default + ".Update";
        public const string Delete = Default + ".Delete";
    }

    public static class Authors
    {
        public const string Default = "SampleApp.Authors";
        public const string Create = Default + ".Create";
        public const string Update = Default + ".Update";
        public const string Delete = Default + ".Delete";
    }
}
