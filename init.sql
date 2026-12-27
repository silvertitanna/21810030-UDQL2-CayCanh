IF OBJECT_ID('Categories') IS NOT NULL RETURN;
CREATE TABLE Categories(Id int identity primary key,Name nvarchar(80) unique not null);
CREATE TABLE Plants(Id int identity primary key,Name nvarchar(100) unique not null,Category int not null references Categories,Cost int not null check(Cost>=0),Price int not null check(Price>0),Stock int not null check(Stock>=0),Icon nvarchar(50) not null,Active bit not null);
CREATE TABLE Customers(Id int identity primary key,Name nvarchar(100) not null,Phone varchar(10) unique not null);
CREATE TABLE Sales(Id int identity primary key,Customer int not null references Customers,Created datetime not null,Status nvarchar(20) not null check(Status in(N'Chờ xử lý',N'Hoàn tất',N'Đã hủy')));
CREATE TABLE Details(SaleId int references Sales,PlantId int references Plants,Name nvarchar(100) not null,Qty int not null check(Qty>0),Cost int not null,Price int not null,primary key(SaleId,PlantId));
INSERT Categories VALUES(N'Cây lá'),(N'Sen đá'),(N'Xương rồng'),(N'Cây hoa'),(N'Cây thân gỗ');
INSERT Plants VALUES
(N'Trầu bà vàng',1,25000,45000,10,N'🌿',1),
(N'Kim tiền',1,29000,52000,11,N'🌿',1),
(N'Lưỡi hổ',1,33000,59000,12,N'🌿',1),
(N'Lan ý',1,37000,66000,13,N'🌿',1),
(N'Sen đá nâu',2,41000,73000,14,N'🪴',1),
(N'Sen đá dù',2,45000,80000,15,N'🪴',1),
(N'Sen đá phật bà',2,49000,87000,16,N'🪴',1),
(N'Sen đá chuỗi ngọc',2,53000,94000,17,N'🪴',1),
(N'Tai thỏ',3,57000,101000,10,N'🌵',1),
(N'Bát tiên',3,61000,108000,11,N'🌵',1),
(N'Kim hổ',3,65000,115000,12,N'🌵',1),
(N'Thanh sơn',3,69000,122000,13,N'🌵',1),
(N'Hồng môn',4,73000,129000,14,N'🌷',1),
(N'Cúc mini',4,77000,136000,15,N'🌷',1),
(N'Lan hồ điệp',4,81000,143000,16,N'🌷',1),
(N'Đồng tiền',4,85000,150000,17,N'🌷',1),
(N'Kim ngân',5,89000,157000,10,N'🌳',1),
(N'Bàng Singapore',5,93000,164000,11,N'🌳',1),
(N'Đa búp đỏ',5,97000,171000,12,N'🌳',1),
(N'Hạnh phúc',5,101000,178000,13,N'🌳',0);
INSERT Customers VALUES (N'Minh Anh','0900000000'),(N'Đức Anh','0900000001'),(N'Hoàng Nam','0900000002'),(N'Thảo Vy','0900000003'),(N'Ngọc Mai','0900000004'),(N'Hải Hà','0900000005'),(N'Bảo An','0900000006'),(N'Gia Huy','0900000007'),(N'Thu Trang','0900000008'),(N'Minh Châu','0900000009');
DECLARE @i int=1;
WHILE @i<=24
BEGIN
INSERT Sales VALUES(1+@i%10,DATEADD(day,@i-24,GETDATE()),CASE @i%6 WHEN 0 THEN N'Chờ xử lý' WHEN 1 THEN N'Đã hủy' ELSE N'Hoàn tất' END);
INSERT Details SELECT @i,Id,Name,1+@i%3,Cost,Price FROM Plants WHERE Id IN (1+@i%19,1+(@i+5)%19);
SET @i+=1;
END;
