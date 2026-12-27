using Microsoft.Data.SqlClient;
var name="LaTest"+Guid.NewGuid().ToString("N");
using var master=new SqlConnection(@"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true;Database=master");
master.Open();
new SqlCommand($"CREATE DATABASE [{name}]",master).ExecuteNonQuery();
try
{
    Environment.SetEnvironmentVariable("LA_DB",master.ConnectionString.Replace("master",name));
    Store.Init();
    Store.Init();
    State Get()=>Store.Run(new("get"));
    void Check(bool condition,string title)
    {
        if(!condition)throw new Exception(title);
        Console.WriteLine("PASS "+title);
    }
    var s=Get();
    Check(s.Plants.Count==20 && s.Sales.Count==24 && s.Groups.Count==5 && s.People.Count==10,"seed");
    var g=Store.Run(new("group",Name:"Test")).Groups.Last();
    Store.Run(new("group",g.Id,"Edited"));
    Check(Store.Run(new("dropGroup",g.Id)).Groups.Count==5,"CRUD");
    try{Store.Run(new("order",1,Cart:new(){{1,1},{2,999}}));throw new Exception();}
    catch(InvalidOperationException){}
    Check(Get().Plants[0].Stock==10 && Get().Sales.Count==24,"rollback");
    var order=Store.Run(new("order",1,Cart:new(){{1,2},{2,1}}),false);
    Check(order.Plants[0].Stock==8 && order.Plants[0].Cost==0,"reserve and hide costs");
    Check(Store.Run(new("cancel",order.Sales[0].Id)).Plants[0].Stock==10,"return stock");
    try{Store.Run(new("cancel",order.Sales[0].Id));throw new Exception();}
    catch(InvalidOperationException){}
    Check(Get().Plants[0].Stock==10,"no double return");
    try{Store.Run(new("dropPlant",1),false);throw new Exception();}
    catch(UnauthorizedAccessException){Console.WriteLine("PASS role");}
}
finally
{
    SqlConnection.ClearAllPools();
    new SqlCommand($"DROP DATABASE [{name}]",master).ExecuteNonQuery();
}
