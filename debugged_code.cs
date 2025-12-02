// ===================================================================
// WAREHOUSEX DEBUGGING AND ERROR RESOLUTION
// Activity 4: Debugging Application Code With Copilot
// ===================================================================

using System;

namespace WarehouseX.OrderProcessing
{
    // -------------------------------------------------------------------
    // ORIGINAL UNOPTIMIZED CODE (NON-RESILIENT)
    // -------------------------------------------------------------------
    // ISSUES IDENTIFIED:
    // 1. No null check for product (NullReferenceException risk)
    // 2. No validation for stock availability (business logic error)
    // 3. No exception handling (application crashes on errors)
    // 4. No validation for order or order.ProductId
    // 5. No transaction handling for data consistency
    //
    // public void ProcessOrder(Order order)
    // {
    //     var product = db.Products.Find(order.ProductId);
    //     product.Stock -= order.Quantity;  // CRASH if product is null!
    //     Console.WriteLine($"Order {order.Id} processed.");
    // }
    // -------------------------------------------------------------------

    public class OrderProcessor
    {
        private readonly DbContext db;

        public OrderProcessor(DbContext dbContext)
        {
            db = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        // -------------------------------------------------------------------
        // DEBUGGED VERSION: Comprehensive Error Handling
        // -------------------------------------------------------------------
        public void ProcessOrder(Order order)
        {
            // VALIDATION 1: Null check for order object
            if (order == null)
            {
                throw new ArgumentNullException(nameof(order), "Order cannot be null.");
            }

            // VALIDATION 2: Check for valid order ID
            if (order.Id <= 0)
            {
                throw new ArgumentException("Invalid order ID.", nameof(order));
            }

            // VALIDATION 3: Check for valid product ID
            if (order.ProductId <= 0)
            {
                throw new ArgumentException("Invalid product ID in order.", nameof(order));
            }

            // VALIDATION 4: Check for valid quantity
            if (order.Quantity <= 0)
            {
                throw new ArgumentException("Order quantity must be greater than zero.", nameof(order));
            }

            try
            {
                // CRITICAL FIX 1: Null check for product
                var product = db.Products.Find(order.ProductId);
                if (product == null)
                {
                    throw new InvalidOperationException($"Product not found. ProductID: {order.ProductId}");
                }

                // CRITICAL FIX 2: Validate stock availability
                if (product.Stock < order.Quantity)
                {
                    throw new InvalidOperationException(
                        $"Insufficient stock. Available: {product.Stock}, Requested: {order.Quantity}");
                }

                // EDGE CASE: Check if product is active/available
                if (!product.IsActive)
                {
                    throw new InvalidOperationException(
                        $"Product {product.Id} is no longer available for purchase.");
                }

                // Process the order (deduct stock)
                product.Stock -= order.Quantity;

                // Save changes to database
                db.SaveChanges();

                Console.WriteLine($"Order {order.Id} processed successfully. Product: {product.Name}, Quantity: {order.Quantity}");
            }
            catch (InvalidOperationException ex)
            {
                // Log and rethrow business logic exceptions
                Console.WriteLine($"Error processing order {order.Id}: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                // Log unexpected errors
                Console.WriteLine($"Unexpected error processing order {order.Id}: {ex.Message}");
                throw new InvalidOperationException($"Failed to process order {order.Id}. Please try again later.", ex);
            }
        }

        // -------------------------------------------------------------------
        // ENHANCED VERSION: Transaction Support & Logging
        // -------------------------------------------------------------------
        public OrderProcessingResult ProcessOrderWithTransaction(Order order)
        {
            // Input validation
            if (order == null)
                return OrderProcessingResult.Failure("Order cannot be null.");

            if (order.Id <= 0)
                return OrderProcessingResult.Failure("Invalid order ID.");

            if (order.ProductId <= 0)
                return OrderProcessingResult.Failure("Invalid product ID.");

            if (order.Quantity <= 0)
                return OrderProcessingResult.Failure("Order quantity must be greater than zero.");

            // Use database transaction for atomic operations
            using (var transaction = db.BeginTransaction())
            {
                try
                {
                    // Retrieve product with row-level locking to prevent race conditions
                    var product = db.Products.FindWithLock(order.ProductId);

                    if (product == null)
                    {
                        return OrderProcessingResult.Failure(
                            $"Product not found. ProductID: {order.ProductId}");
                    }

                    if (!product.IsActive)
                    {
                        return OrderProcessingResult.Failure(
                            $"Product {product.Name} is no longer available.");
                    }

                    if (product.Stock < order.Quantity)
                    {
                        return OrderProcessingResult.Failure(
                            $"Insufficient stock for {product.Name}. Available: {product.Stock}, Requested: {order.Quantity}");
                    }

                    // Deduct stock
                    product.Stock -= order.Quantity;

                    // Update order status
                    order.Status = OrderStatus.Processed;
                    order.ProcessedDate = DateTime.UtcNow;

                    // Save changes
                    db.SaveChanges();

                    // Commit transaction
                    transaction.Commit();

                    return OrderProcessingResult.Success(
                        $"Order {order.Id} processed successfully.");
                }
                catch (Exception ex)
                {
                    // Rollback transaction on any error
                    transaction.Rollback();

                    // Log error (in production, use proper logging framework)
                    Console.WriteLine($"Error processing order {order.Id}: {ex.Message}");

                    return OrderProcessingResult.Failure(
                        $"Failed to process order {order.Id}. Error: {ex.Message}");
                }
            }
        }

        // -------------------------------------------------------------------
        // EDGE CASES HANDLED
        // -------------------------------------------------------------------
        // 1. Null order object
        // 2. Null product (product not found in database)
        // 3. Invalid order ID (zero or negative)
        // 4. Invalid product ID (zero or negative)
        // 5. Invalid quantity (zero or negative)
        // 6. Insufficient stock
        // 7. Product no longer active/available
        // 8. Database connection failures
        // 9. Concurrent order processing (race conditions) - handled with transactions
        // 10. Unexpected exceptions during processing
        // -------------------------------------------------------------------
    }

    // Supporting classes
    public class Order
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public OrderStatus Status { get; set; }
        public DateTime? ProcessedDate { get; set; }
    }

    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Stock { get; set; }
        public bool IsActive { get; set; }
    }

    public enum OrderStatus
    {
        Pending,
        Processed,
        Failed,
        Cancelled
    }

    public class OrderProcessingResult
    {
        public bool IsSuccess { get; private set; }
        public string Message { get; private set; }

        private OrderProcessingResult(bool success, string message)
        {
            IsSuccess = success;
            Message = message;
        }

        public static OrderProcessingResult Success(string message)
            => new OrderProcessingResult(true, message);

        public static OrderProcessingResult Failure(string message)
            => new OrderProcessingResult(false, message);
    }

    // Simplified DbContext for demonstration
    public class DbContext
    {
        public IQueryable<Product> Products { get; set; }
        public void SaveChanges() { }
        public ITransaction BeginTransaction() => null;
    }

    public interface ITransaction : IDisposable
    {
        void Commit();
        void Rollback();
    }
}
