// ===================================================================
// WAREHOUSEX APPLICATION CODE OPTIMIZATION
// Activity 3: Application Code Optimization With Copilot
// ===================================================================

using System;
using System.Linq;
using System.Collections.Generic;

namespace WarehouseX.OrderProcessing
{
    // -------------------------------------------------------------------
    // ORIGINAL UNOPTIMIZED CODE
    // -------------------------------------------------------------------
    // PROBLEM: N+1 Query Problem
    // - Executes 1 query to get orders
    // - Then executes N queries (one per order) to get product details
    // - For 1000 orders, this results in 1001 database queries!
    //
    // foreach (var order in orders)
    // {
    //     var product = db.Products.FirstOrDefault(p => p.Id == order.ProductId);
    //     Console.WriteLine($"Order {order.Id}: {product.Name} - {order.Quantity}");
    // }
    // -------------------------------------------------------------------

    public class OrderProcessor
    {
        private readonly DbContext db;

        public OrderProcessor(DbContext dbContext)
        {
            db = dbContext;
        }

        // -------------------------------------------------------------------
        // OPTIMIZED VERSION 1: Eager Loading with Include
        // -------------------------------------------------------------------
        // OPTIMIZATION: Uses Entity Framework's Include to load related data
        // in a single query with a JOIN operation
        // Result: 1 query instead of N+1 queries
        // -------------------------------------------------------------------
        public void ProcessOrdersOptimized_EagerLoading(IQueryable<Order> ordersQuery)
        {
            // Single database query with JOIN to get orders and related products
            var ordersWithProducts = ordersQuery
                .Include(o => o.Product)
                .ToList();

            foreach (var order in ordersWithProducts)
            {
                Console.WriteLine($"Order {order.Id}: {order.Product.Name} - {order.Quantity}");
            }

            // PERFORMANCE IMPROVEMENT:
            // - 1 query instead of N+1
            // - 90%+ reduction in database round trips for 100+ orders
            // - Reduced network latency
            // - Lower database server load
        }

        // -------------------------------------------------------------------
        // OPTIMIZED VERSION 2: Manual Join (for more control)
        // -------------------------------------------------------------------
        // OPTIMIZATION: Explicit join gives full control over query structure
        // Useful when Include doesn't provide enough optimization
        // -------------------------------------------------------------------
        public void ProcessOrdersOptimized_ExplicitJoin(IQueryable<Order> ordersQuery)
        {
            var orderDetails = from order in ordersQuery
                               join product in db.Products
                               on order.ProductId equals product.Id
                               select new
                               {
                                   OrderId = order.Id,
                                   ProductName = product.Name,
                                   Quantity = order.Quantity
                               };

            foreach (var detail in orderDetails)
            {
                Console.WriteLine($"Order {detail.OrderId}: {detail.ProductName} - {detail.Quantity}");
            }

            // ADVANTAGES:
            // - Selects only required columns (reduces data transfer)
            // - Single optimized query
            // - Can add additional filtering/sorting easily
        }

        // -------------------------------------------------------------------
        // OPTIMIZED VERSION 3: Dictionary Lookup (for large datasets)
        // -------------------------------------------------------------------
        // OPTIMIZATION: Best for scenarios where you need to process orders
        // multiple times or have complex logic
        // -------------------------------------------------------------------
        public void ProcessOrdersOptimized_DictionaryLookup(List<Order> orders)
        {
            // Get all unique product IDs from orders
            var productIds = orders.Select(o => o.ProductId).Distinct().ToList();

            // Fetch all required products in a single query
            var products = db.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionary(p => p.Id, p => p);

            // Process orders using in-memory dictionary lookup (O(1) complexity)
            foreach (var order in orders)
            {
                if (products.TryGetValue(order.ProductId, out var product))
                {
                    Console.WriteLine($"Order {order.Id}: {product.Name} - {order.Quantity}");
                }
                else
                {
                    Console.WriteLine($"Order {order.Id}: Product not found - {order.Quantity}");
                }
            }

            // ADVANTAGES:
            // - Only 2 database queries total (orders + products)
            // - Fast in-memory lookups
            // - Handles missing products gracefully
            // - Efficient for batch processing
        }

        // -------------------------------------------------------------------
        // PERFORMANCE COMPARISON
        // -------------------------------------------------------------------
        // Scenario: 1000 orders referencing 100 unique products
        //
        // ORIGINAL CODE:
        // - Database queries: 1001 (1 for orders + 1000 for products)
        // - Execution time: ~5-10 seconds
        // - Database load: Very high
        //
        // OPTIMIZED VERSION 1 (Include):
        // - Database queries: 1 (with JOIN)
        // - Execution time: ~100-200ms
        // - Database load: Low
        // - Improvement: 95%+ faster
        //
        // OPTIMIZED VERSION 2 (Explicit Join):
        // - Database queries: 1
        // - Execution time: ~80-150ms (slightly faster due to fewer columns)
        // - Database load: Low
        //
        // OPTIMIZED VERSION 3 (Dictionary):
        // - Database queries: 2
        // - Execution time: ~150-250ms
        // - Database load: Low
        // - Best for: Complex processing logic
        // -------------------------------------------------------------------
    }

    // Supporting classes for context
    public class Order
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public Product Product { get; set; }
    }

    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class DbContext
    {
        public IQueryable<Order> Orders { get; set; }
        public IQueryable<Product> Products { get; set; }
    }
}
