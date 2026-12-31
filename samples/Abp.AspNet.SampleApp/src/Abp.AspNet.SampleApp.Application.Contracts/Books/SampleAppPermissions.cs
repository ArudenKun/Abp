namespace Abp.AspNet.SampleApp.Books;

public static class SampleAppPermissions
{
    public const string BooksGroup = "Books";

    public static class Books
    {
        public const string Default = "SampleApp.Books";
        public const string Create = Default + ".Create";
        public const string Update = Default + ".Update";
        public const string Delete = Default + ".Delete";
    }
}
