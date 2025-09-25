CREATE TABLE Sales (
    SaleID INT IDENTITY(1,1) PRIMARY KEY,
    SalesPerson NVARCHAR(50),
    Customer NVARCHAR(50),
    SalesAmount DECIMAL(10, 2)
)

INSERT INTO Sales (SalesPerson, Customer, SalesAmount) VALUES
('HansMartin', 'ADECCO', 100000.00),
('OlavKindt', 'Sparebanken Norge', 150000.00),
('EndreLidal', 'Vegdirektoratet', 200000.00),
('HansMartin', 'Rederiet Oddfjell', 250000.00),
('OlavKindt', 'Helse Vest', 300000.00)
GO

SELECT * FROM sales

CREATE USER HansMartin WITHOUT LOGIN
CREATE USER OlavKindt WITHOUT LOGIN
CREATE USER EndreLidal WITHOUT LOGIN

GRANT SELECT ON Sales TO HansMartin
GRANT SELECT ON Sales TO OlavKindt
GRANT SELECT ON Sales TO EndreLidal
GO

CREATE FUNCTION dbo.fn_SalesSecurityPredicate(@SalesPerson AS sysname)
RETURNS TABLE
WITH SCHEMABINDING
AS
RETURN SELECT 1 AS fn_SalesSecurityPredicate_Result
WHERE @SalesPerson = USER_NAME()
GO

CREATE SECURITY POLICY SalesSecurityPolicy
ADD FILTER PREDICATE dbo.fn_SalesSecurityPredicate(SalesPerson)
ON dbo.Sales
WITH (STATE = ON)
GO

-- Oppgave kjør som en bruker
-- Bruk EXECUTE AS USER = 'HansMartin'
-- Kjør en vanlig select
-- Bruk REVERT for å gå tilbake til opprinnelig bruker

select * from master.sys.server_principals
SELECT * FROM sysusers
GO

DROP SECURITY POLICY SalesSecurityPolicy;
DROP FUNCTION dbo.fn_SalesSecurityPredicate;
DROP USER HansMartin;
DROP USER OlavKindt;
DROP USER EndreLidal;
DROP TABLE Sales;
GO
