namespace Volo.Abp.AspNet.Cache.Method;

public static class AutoCacheConstants
{
    public const string CacheName = "AbpAspNetMethodCache";

    public const string KeySeparator = ":";

    public const string AllBucketsKey = "*";

    public const string EntityKeyBucketPrefix = "pk:";

    public static class Scopes
    {
        public const string Anonymous = "Anonymous";
        public const string Authenticated = "Authenticated";
        public const string Unauthenticated = "Unauthenticated";
    }
}
