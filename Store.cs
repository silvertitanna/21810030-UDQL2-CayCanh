using Microsoft.Data.SqlClient;
using System.Data;


public static class Store
{
    static readonly string connection = Environment.GetEnvironmentVariable("LA_DB") ??
        @"Server=(localdb)\MSSQLLocalDB;Database=La21810030;Integrated Security=true;TrustServerCertificate=true";

    public static void Init()
    {
        if(Environment.GetEnvironmentVariable("LA_DB")==null)
        {
            using var master=new SqlConnection(connection.Replace("La21810030","master"));
            master.Open();
            new SqlCommand("IF DB_ID('La21810030') IS NULL CREATE DATABASE La21810030",master).ExecuteNonQuery();
        }
        using var db=new SqlConnection(connection);
        db.Open();
        using var tx=db.BeginTransaction();
        new SqlCommand(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"init.sql")),db,tx).ExecuteNonQuery();
        tx.Commit();
    }

    public static State Run(Request r,bool admin=true)
    {
        using var db=new SqlConnection(connection);
        db.Open();
        using var tx=db.BeginTransaction(IsolationLevel.Serializable);
        SqlCommand Cmd(string sql,params object[] values)
        {
            var cmd=new SqlCommand(sql,db,tx);
            for(int i=0;i<values.Length;i++) cmd.Parameters.AddWithValue("@p"+i,values[i]);
            return cmd;
        }
        void Change(string sql,params object[] values)
        {
            if(Cmd(sql,values).ExecuteNonQuery()==0) throw new InvalidOperationException("Dữ liệu đã thay đổi hoặc không đủ tồn kho.");
        }
        List<T> Read<T>(string sql,Func<SqlDataReader,T> map)
        {
            using var rows=Cmd(sql).ExecuteReader();
            var result=new List<T>();
            while(rows.Read()) result.Add(map(rows));
            return result;
        }
        if(!admin && r.Action is not ("get" or "order" or "person" or "finish" or "cancel"))
            throw new UnauthorizedAccessException();
        var name=r.Name?.Trim();
        if(r.Action is "group" or "person" && string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Thiếu tên.");
        switch(r.Action)
        {
            case "get": break;
            case "group":
                Change(r.Id==0?"INSERT Categories VALUES(@p0)":"UPDATE Categories SET Name=@p0 WHERE Id=@p1",name,r.Id);
                break;
            case "person":
                if(!System.Text.RegularExpressions.Regex.IsMatch(r.Phone,@"^0[0-9]{9}$")) throw new ArgumentException("Số điện thoại phải có 10 chữ số, bắt đầu bằng 0.");
                Change(r.Id==0?"INSERT Customers VALUES(@p0,@p1)":"UPDATE Customers SET Name=@p0,Phone=@p1 WHERE Id=@p2",name,r.Phone,r.Id);
                break;
            case "plant":
                var p=r.Product;
                if(p==null || string.IsNullOrWhiteSpace(p.Name) || p.Cost<0 || p.Price<=0 || p.Stock<0 || string.IsNullOrWhiteSpace(p.Icon)) throw new ArgumentException("Kiểm tra thông tin cây.");
                Change(p.Id==0?"INSERT Plants VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6)":
                    "UPDATE Plants SET Name=@p0,Category=@p1,Cost=@p2,Price=@p3,Stock=@p4,Icon=@p5,Active=@p6 WHERE Id=@p7",
                    p.Name.Trim(),p.Category,p.Cost,p.Price,p.Stock,p.Icon,p.Active,p.Id);
                break;
            case "dropGroup": Change("DELETE Categories WHERE Id=@p0",r.Id); break;
            case "dropPerson": Change("DELETE Customers WHERE Id=@p0",r.Id); break;
            case "dropPlant": Change("DELETE Plants WHERE Id=@p0",r.Id); break;
            case "order":
                if(r.Cart==null || r.Cart.Count==0) throw new ArgumentException("Giỏ trống.");
                int id=(int)Cmd("INSERT Sales OUTPUT inserted.Id VALUES(@p0,GETDATE(),N'Chờ xử lý')",r.Id).ExecuteScalar();
                foreach(var (item,q) in r.Cart.OrderBy(x=>x.Key))
                {
                    if(q<=0) throw new ArgumentException("Số lượng phải dương.");
                    Change("UPDATE Plants SET Stock=Stock-@p0 WHERE Id=@p1 AND Stock>=@p0 AND Active=1",q,item);
                    Change("INSERT Details SELECT @p0,Id,Name,@p1,Cost,Price FROM Plants WHERE Id=@p2",id,q,item);
                }
                break;
            case "finish": case "cancel":
                Change("UPDATE Sales SET Status=@p0 WHERE Id=@p1 AND Status=N'Chờ xử lý'",r.Action=="finish"?"Hoàn tất":"Đã hủy",r.Id);
                if(r.Action=="cancel") Change("UPDATE p SET Stock=Stock+d.Qty FROM Plants p JOIN Details d ON p.Id=d.PlantId WHERE d.SaleId=@p0",r.Id);
                break;
            default: throw new ArgumentException("Thao tác không hợp lệ.");
        }
        var state=new State(
            Read("SELECT * FROM Categories ORDER BY Id",x=>new Group(x.GetInt32(0),x.GetString(1))),
            Read("SELECT * FROM Plants ORDER BY Id",x=>new Plant(x.GetInt32(0),x.GetString(1),x.GetInt32(2),admin?x.GetInt32(3):0,x.GetInt32(4),x.GetInt32(5),x.GetString(6),x.GetBoolean(7))),
            Read("SELECT * FROM Customers ORDER BY Id",x=>new Person(x.GetInt32(0),x.GetString(1),x.GetString(2))),
            Read("SELECT * FROM Sales ORDER BY Id DESC",x=>new Sale(x.GetInt32(0),x.GetInt32(1),x.GetDateTime(2),x.GetString(3))),
            Read("SELECT * FROM Details",x=>new Line(x.GetInt32(0),x.GetInt32(1),x.GetString(2),x.GetInt32(3),admin?x.GetInt32(4):0,x.GetInt32(5))));
        tx.Commit();
        return state;
    }
}
