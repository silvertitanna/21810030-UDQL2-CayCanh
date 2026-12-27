using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using System.Net.Http;
using System.Net.Http.Json;
using Windows.Foundation;
using Windows.UI;

namespace La;

public partial class MainWindow:Window
{
    readonly StackPanel page=new(){Spacing=12,Padding=new Thickness(28)};
    readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};
    readonly Grid root=new(){Background=Brush(245,249,245)};
    readonly Dictionary<int,int> cart=new();
    readonly HttpClient api=new(){BaseAddress=new Uri("http://127.0.0.1:5189/")};
    State data;
    bool admin=true,busy;
    int view,customer;
    string filter="";
    static SolidColorBrush Brush(byte r,byte g,byte b)=>new(Color.FromArgb(255,r,g,b));
    static TextBlock Label(string text,double size=15)=>new(){Text=text,FontSize=size,Foreground=Brush(25,67,53),VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
    static StackPanel Row(params UIElement[] items)
    {
        var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=10};
        foreach(var item in items)row.Children.Add(item);
        return row;
    }
    static Button Btn(string title,Action action,bool primary=false)
    {
        var b=new Button{Content=title};
        if(primary){b.Background=Brush(20,102,78);b.Foreground=Brush(255,255,255);}
        b.Click+=(_,_)=>action();
        return b;
    }
    static TextBox Box(string title,string value="",double width=180)=>new(){Header=title,Text=value,Width=width};
    static ComboBox Pick(string title,IEnumerable<string> items,int index=0)=>new(){Header=title,ItemsSource=items.ToList(),SelectedIndex=index,MinWidth=155};
    public MainWindow()
    {
        Title="Lá • Cây cảnh văn phòng";
        Content=root;
        root.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        root.RowDefinitions.Add(new(){Height=GridLength.Auto});
        root.Children.Add(new ScrollViewer{Content=page,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollMode=ScrollMode.Enabled});
        Grid.SetRow(status,1);
        status.Margin=new Thickness(28,8,28,12);
        root.Children.Add(status);
#if FINAL
        var user=Box("Tài khoản","admin",280);
        var pass=new PasswordBox{Header="Mật khẩu",Width=280};
        page.HorizontalAlignment=HorizontalAlignment.Center;
        page.VerticalAlignment=VerticalAlignment.Center;
        page.Children.Add(Label("Lá   /   Đăng nhập",30));
        page.Children.Add(user);
        page.Children.Add(pass);
        page.Children.Add(Btn("Đăng nhập",async ()=>{
            if(busy)return;
            busy=true;
            try{
                string account=user.Text.Trim();
                var response=await api.PostAsJsonAsync("login",new{User=account,Password=pass.Password});
                if(!response.IsSuccessStatusCode){status.Text="Sai tài khoản hoặc mật khẩu.";return;}
                admin=account=="admin";
                view=admin?0:2;
                page.HorizontalAlignment=HorizontalAlignment.Stretch;
                page.VerticalAlignment=VerticalAlignment.Stretch;
                busy=false;
                Load(new("get"));
            }catch{status.Text="Không kết nối được API.";}
            finally{busy=false;}
        },true));
#else
        page.Loaded+=Start;
#endif
    }
#if !FINAL
    async void Start(object sender,RoutedEventArgs args)
    {
        page.Loaded-=Start;
        status.Text="Đang mở SQL Server…";
        try{await Task.Run(Store.Init);Load(new("get"));}
        catch(Exception ex){status.Text=ex.Message;page.Children.Add(Btn("Thử lại",()=>Start(sender,args)));}
    }
#endif
    async void Load(Request request)
    {
        if(busy)return;
        busy=true;
        page.IsHitTestVisible=false;
        try{
#if FINAL
            var response=await api.PostAsJsonAsync("shop",request);
            if(!response.IsSuccessStatusCode){status.Text="Không thể thực hiện. "+await response.Content.ReadAsStringAsync();return;}
            data=await response.Content.ReadFromJsonAsync<State>();
#else
            data=await Task.Run(()=>Store.Run(request));
#endif
            if(request.Action=="order")cart.Clear();
            status.Text=request.Action=="get"?"Đã tải dữ liệu.":"Đã lưu thay đổi.";
            ShowPage();
        }catch(Exception ex){status.Text=ex.Message;}
        finally{busy=false;page.IsHitTestVisible=true;}
    }
    void ShowPage()
    {
        page.Children.Clear();
        var nav=Row(Label("LÁ   /   "+(admin?"Quản trị":"Bán hàng"),21));
        string[] titles={"Cây cảnh","Danh mục","Khách hàng","Bán hàng","Đơn hàng","Thống kê"};
        foreach(int i in Enumerable.Range(0,6))
            if(admin || i is 2 or 3 or 4)
                nav.Children.Add(Btn(titles[i],()=>{view=i;filter="";status.Text="";ShowPage();},view==i));
        page.Children.Add(nav);
        page.Children.Add(Label(titles[view],28));
        if(view==5){Charts();return;}
        var search=new TextBox{PlaceholderText="Tìm theo tên, mã hoặc trạng thái",Width=285,Text=filter};
        page.Children.Add(Row(search,Btn("Tìm",()=>{filter=search.Text.Trim();ShowPage();}),Btn("Làm mới",()=>{filter="";Load(new("get"));})));
        if(view==0)PlantForm(null);
        if(view==1 || view==2)ContactForm(0,"","");
        if(view==3)Basket();
        var list=new StackPanel{Spacing=6};
        page.Children.Add(list);
        void Item(string text,params UIElement[] actions)
        {
            if(!text.Contains(filter,StringComparison.CurrentCultureIgnoreCase))return;
            var row=Row(Label(text));
            foreach(var action in actions)row.Children.Add(action);
            list.Children.Add(new Border{Background=Brush(255,255,255),CornerRadius=new CornerRadius(8),Padding=new Thickness(12,7,12,7),Child=row});
        }
        if(view==1)foreach(var g in data.Groups)
            Item($"{g.Id}   {g.Name}",Btn("Sửa",()=>ContactForm(g.Id,g.Name,"")),Remove("dropGroup",g.Id));
        if(view==2)foreach(var c in data.People)
        {
            var edit=Btn("Sửa",()=>ContactForm(c.Id,c.Name,c.Phone));
            if(admin)Item($"{c.Id}   {c.Name}   ·   {c.Phone}",edit,Remove("dropPerson",c.Id));
            else Item($"{c.Id}   {c.Name}   ·   {c.Phone}",edit);
        }
        if(view==0 || view==3)foreach(var p in data.Plants)
        {
            string text=$"{p.Icon}   {p.Id}   {p.Name}   ·   {data.Groups.First(g=>g.Id==p.Category).Name}   ·   {p.Price:N0} đ   ·   Tồn {p.Stock}";
            if(view==0)Item(text+(p.Active?"   Đang bán":"   Ngừng bán"),Btn("Sửa",()=>PlantForm(p)),Remove("dropPlant",p.Id));
            else if(p.Active && p.Stock>0)Item(text,Btn("+ Giỏ",()=>{
                int q=cart.GetValueOrDefault(p.Id);
                if(q<p.Stock){cart[p.Id]=q+1;ShowPage();}else status.Text="Đã đạt số lượng tồn.";
            }));
        }
        if(view==4)foreach(var s in data.Sales)
        {
            var lines=data.Lines.Where(l=>l.SaleId==s.Id);
            string text=$"#{s.Id}   {s.Created:dd/MM/yyyy HH:mm}   ·   {data.People.First(c=>c.Id==s.Customer).Name}   ·   {s.Status}   ·   {lines.Sum(l=>(decimal)l.Price*l.Qty):N0} đ";
            var detail=Btn("Chi tiết",async ()=>await Dialog("Đơn #"+s.Id,string.Join("\n",lines.Select(l=>$"{l.Name}  × {l.Qty}  @ {l.Price:N0} đ"))));
            if(s.Status=="Chờ xử lý")Item(text,detail,Btn("Hoàn tất",()=>Load(new("finish",s.Id)),true),Remove("cancel",s.Id));
            else Item(text,detail);
        }
        if(list.Children.Count==0)list.Children.Add(Label("Không có dữ liệu phù hợp."));
    }
    async Task<bool> Dialog(string title,string text,bool confirm=false)
    {
        var d=new ContentDialog{Title=title,Content=text,XamlRoot=root.XamlRoot,CloseButtonText="Đóng",PrimaryButtonText=confirm?"Đồng ý":""};
        return await d.ShowAsync()==ContentDialogResult.Primary;
    }
    Button Remove(string action,int id)=>Btn(action=="cancel"?"Hủy đơn":"Xóa",async ()=>{
        if(await Dialog("Xác nhận",action=="cancel"?"Hủy đơn và hoàn kho?":"Xóa mục đã chọn?",true))Load(new(action,id));
    });
    void Form(UIElement content)
    {
        if(page.Children.Count>3)page.Children[3]=content;
        else page.Children.Add(content);
    }
    void ContactForm(int id,string name,string phone)
    {
        var n=Box("Tên",name,240);
        var tel=Box("Điện thoại",phone);
        var row=Row(n);
        if(view==2)row.Children.Add(tel);
        row.Children.Add(Btn(id==0?"Thêm":"Lưu sửa",()=>Load(new(view==1?"group":"person",id,n.Text,tel.Text)),true));
        if(id!=0)row.Children.Add(Btn("Bỏ qua",ShowPage));
        Form(row);
    }
    void PlantForm(Plant p)
    {
        var name=Box("Tên cây",p?.Name??"");
        var category=Pick("Danh mục",data.Groups.Select(g=>g.Name),p==null?0:data.Groups.FindIndex(g=>g.Id==p.Category));
        var icon=Pick("Hình",new[]{"🌿","🪴","🌵","🌷","🌳","🌱","🌻","🌸","🍀","🌴"});
        if(p!=null)icon.SelectedItem=p.Icon;
        var cost=Box("Giá vốn",p?.Cost.ToString()??"",105);
        var price=Box("Giá bán",p?.Price.ToString()??"",105);
        var stock=Box("Tồn",p?.Stock.ToString()??"",80);
        var active=new CheckBox{Content="Đang bán",IsChecked=p?.Active??true};
        var save=Btn(p==null?"Thêm cây":"Lưu sửa",()=>{
            if(category.SelectedIndex<0 || !int.TryParse(cost.Text,out int c) || !int.TryParse(price.Text,out int b) || !int.TryParse(stock.Text,out int q))
            {status.Text="Chọn danh mục và nhập giá, tồn bằng số nguyên.";return;}
            Load(new("plant",Product:new(p?.Id??0,name.Text,data.Groups[category.SelectedIndex].Id,c,b,q,(string)icon.SelectedItem,active.IsChecked==true)));
        },true);
        Form(new StackPanel{Spacing=6,Children={Row(name,category,icon,active),Row(cost,price,stock,save,Btn("Đặt lại",ShowPage))}});
    }
    void Basket()
    {
        var people=Pick("Khách hàng",data.People.Select(c=>c.Name+" · "+c.Phone),Math.Max(0,data.People.FindIndex(c=>c.Id==customer)));
        people.SelectionChanged+=(_,_)=>{if(people.SelectedIndex>=0)customer=data.People[people.SelectedIndex].Id;};
        decimal total=0;
        foreach(var (id,q) in cart.ToArray())
        {
            var p=data.Plants.Find(x=>x.Id==id);
            if(p==null){cart.Remove(id);continue;}
            total+=(decimal)p.Price*q;
            page.Children.Add(Row(Label($"{p.Name} × {q}"),Btn("−",()=>{if(--cart[id]==0)cart.Remove(id);ShowPage();})));
        }
        page.Children.Add(Row(people,Label($"Tổng {total:N0} đ",19),Btn("Tạo đơn",()=>{
            if(people.SelectedIndex<0 || cart.Count==0){status.Text="Chọn khách và thêm cây vào giỏ.";return;}
            Load(new("order",data.People[people.SelectedIndex].Id,Cart:new(cart)));
        },true),Btn("Bỏ giỏ",()=>{cart.Clear();ShowPage();})));
    }
}
