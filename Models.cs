public record Plant(int Id,string Name,int Category,int Cost,int Price,int Stock,string Icon,bool Active);
public record Person(int Id,string Name,string Phone);
public record Group(int Id,string Name);
public record Sale(int Id,int Customer,DateTime Created,string Status);
public record Line(int SaleId,int PlantId,string Name,int Qty,int Cost,int Price);
public record State(List<Group> Groups,List<Plant> Plants,List<Person> People,List<Sale> Sales,List<Line> Lines);
public record Request(string Action,int Id=0,string Name="",string Phone="",Plant Product=null,Dictionary<int,int> Cart=null);
