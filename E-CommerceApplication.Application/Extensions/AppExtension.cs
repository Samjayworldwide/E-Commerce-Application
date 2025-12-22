namespace E_CommerceApplication.Application.Extensions;

public static class AppExtension
{
    public const string ProductTag = "products:all";

    public const string ProductCacheKey = "product:";

    public const string AllPaginatedProductsCacheKey = "products:all:paginated:";

    public const string AllPaginatedProductsByCategoryCacheKey = "products:all:paginated:category:";
    
    public const string UserCartCacheKey = "user:cart:";

    public const string UserOrderCacheKey = "user:order:";
    
    public const string UserOrderTag =  "user:order:tag";
    
    public const string UserPaymentCacheKey = "user:payment:";
}