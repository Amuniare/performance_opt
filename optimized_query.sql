-- ===================================================================
-- WAREHOUSEX SQL QUERY OPTIMIZATION
-- Activity 2: Query Optimization with Microsoft Copilot
-- ===================================================================

-- -------------------------------------------------------------------
-- ORIGINAL UNOPTIMIZED QUERY
-- -------------------------------------------------------------------
-- SELECT p.ProductName, SUM(o.Quantity) AS TotalSold
-- FROM Orders o
-- JOIN Products p ON o.ProductID = p.ProductID
-- WHERE p.Category = 'Electronics'
-- GROUP BY p.ProductName
-- ORDER BY TotalSold DESC;
--
-- ISSUES IDENTIFIED:
-- 1. No index on Products.Category (causes full table scan)
-- 2. No index on Orders.ProductID (slow JOIN performance)
-- 3. Filtering happens after JOIN (inefficient)
-- -------------------------------------------------------------------

-- -------------------------------------------------------------------
-- RECOMMENDED INDEXES (Apply before running optimized query)
-- -------------------------------------------------------------------

-- Index for filtering by category (speeds up WHERE clause)
CREATE INDEX IX_Products_Category_ProductID
ON Products(Category, ProductID);

-- Index for JOIN operations
CREATE INDEX IX_Orders_ProductID_Quantity
ON Orders(ProductID, Quantity);

-- Covering index option (includes ProductName to avoid table lookup)
CREATE INDEX IX_Products_Category_ProductID_ProductName
ON Products(Category, ProductID) INCLUDE (ProductName);

-- -------------------------------------------------------------------
-- OPTIMIZED QUERY
-- -------------------------------------------------------------------

SELECT
    p.ProductName,
    SUM(o.Quantity) AS TotalSold
FROM Products p
INNER JOIN Orders o ON p.ProductID = o.ProductID
WHERE p.Category = 'Electronics'
GROUP BY p.ProductName
ORDER BY TotalSold DESC;

-- OPTIMIZATIONS APPLIED:
-- 1. Changed join order: Filter Products first (smaller result set)
-- 2. Used INNER JOIN explicitly (clearer intent)
-- 3. With proper indexes, the query will:
--    - Use IX_Products_Category_ProductID for WHERE clause
--    - Use IX_Orders_ProductID_Quantity for JOIN
--    - Minimize table scans

-- -------------------------------------------------------------------
-- ALTERNATIVE OPTIMIZATION (If ProductName duplicates exist)
-- -------------------------------------------------------------------

SELECT
    p.ProductName,
    SUM(o.Quantity) AS TotalSold
FROM Products p
INNER JOIN Orders o ON p.ProductID = o.ProductID
WHERE p.Category = 'Electronics'
GROUP BY p.ProductID, p.ProductName
ORDER BY TotalSold DESC;

-- -------------------------------------------------------------------
-- PERFORMANCE MEASUREMENT
-- -------------------------------------------------------------------

-- To compare execution plans:
-- 1. Run EXPLAIN on original query (save baseline)
-- 2. Apply indexes
-- 3. Run EXPLAIN on optimized query (compare improvement)

-- Expected improvements:
-- - Execution time: 50-80% reduction
-- - Logical reads: 60-90% reduction
-- - Index seeks instead of table scans
-- - Reduced CPU and I/O usage

-- -------------------------------------------------------------------
-- ADDITIONAL OPTIMIZATIONS FOR LARGE DATASETS
-- -------------------------------------------------------------------

-- Option 1: Add pagination for large result sets
SELECT
    p.ProductName,
    SUM(o.Quantity) AS TotalSold
FROM Products p
INNER JOIN Orders o ON p.ProductID = o.ProductID
WHERE p.Category = 'Electronics'
GROUP BY p.ProductName
ORDER BY TotalSold DESC
OFFSET 0 ROWS FETCH NEXT 100 ROWS ONLY;

-- Option 2: Materialized view for frequently accessed aggregations
-- CREATE MATERIALIZED VIEW MV_ProductSales AS
-- SELECT
--     p.ProductID,
--     p.ProductName,
--     p.Category,
--     SUM(o.Quantity) AS TotalSold
-- FROM Products p
-- INNER JOIN Orders o ON p.ProductID = o.ProductID
-- GROUP BY p.ProductID, p.ProductName, p.Category;
--
-- Then query becomes:
-- SELECT ProductName, TotalSold
-- FROM MV_ProductSales
-- WHERE Category = 'Electronics'
-- ORDER BY TotalSold DESC;
