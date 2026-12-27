using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace La;

public partial class MainWindow
{
    void Charts()
    {
        var days=Pick("Khoảng thời gian",new[]{"7 ngày","30 ngày","90 ngày"},1);
        var report=new StackPanel{Spacing=14};
        page.Children.Add(days);
        page.Children.Add(report);
        void Draw()
        {
            report.Children.Clear();
            int n=new[]{7,30,90}[days.SelectedIndex];
            var first=DateTime.Today.AddDays(1-n);
            var sales=data.Sales.Where(s=>s.Created>=first && s.Status=="Hoàn tất").ToDictionary(s=>s.Id);
            var lines=data.Lines.Where(l=>sales.ContainsKey(l.SaleId)).ToArray();
            decimal revenue=lines.Sum(l=>(decimal)l.Price*l.Qty);
            report.Children.Add(Label($"{sales.Count} đơn   •   Doanh thu {revenue:N0} đ   •   Lãi gộp {revenue-lines.Sum(l=>(decimal)l.Cost*l.Qty):N0} đ",20));
            if(revenue==0)return;
            var colors=new[]{Brush(22,121,99),Brush(236,167,62),Brush(106,141,196),Brush(184,87,91),Brush(133,101,157)};
            var pie=new Canvas{Width=164,Height=164};
            var legend=new StackPanel{Spacing=6};
            double angle=0;
            int i=0;
            foreach(var g in lines.GroupBy(l=>data.Plants.First(p=>p.Id==l.PlantId).Category))
            {
                double part=(double)(g.Sum(l=>(decimal)l.Price*l.Qty)/revenue);
                var color=colors[i++%colors.Length];
                var slice=new Polygon{Fill=color};
                slice.Points.Add(new Point(80,80));
                for(int j=0;j<=90;j++){
                    double a=angle+Math.PI*2*part*j/90;
                    slice.Points.Add(new Point(80+78*Math.Cos(a),80+78*Math.Sin(a)));
                }
                angle+=Math.PI*2*part;
                pie.Children.Add(slice);
                var label=Label($"● {data.Groups.First(x=>x.Id==g.Key).Name}  {part:P1}");
                label.Foreground=color;
                legend.Children.Add(label);
            }
            report.Children.Add(Label("Tỷ trọng doanh thu theo danh mục",18));
            report.Children.Add(Row(pie,legend));
            report.Children.Add(Label("Số cây bán chạy nhất",18));
            var top=lines.GroupBy(l=>l.Name).Select(g=>new{g.Key,Q=g.Sum(l=>l.Qty)}).OrderByDescending(x=>x.Q).Take(5).ToList();
            foreach(var p in top)report.Children.Add(Row(new Rectangle{Width=300.0*p.Q/top[0].Q,Height=18,Fill=colors[0]},Label($"{p.Key}   {p.Q}")));
            var values=Enumerable.Range(0,n).Select(d=>lines.Where(l=>sales[l.SaleId].Created.Date==first.AddDays(d)).Sum(l=>(double)l.Price*l.Qty)).ToArray();
            report.Children.Add(Label($"Doanh thu ngày   •   {first:dd/MM} đến {DateTime.Today:dd/MM}   •   Cao nhất {values.Max():N0} đ",18));
            var graph=new Polyline{Stroke=colors[0],StrokeThickness=3,Width=680,Height=150,HorizontalAlignment=Microsoft.UI.Xaml.HorizontalAlignment.Left};
            for(int d=0;d<n;d++)graph.Points.Add(new Point(4+670.0*d/(n-1),144-138*values[d]/values.Max()));
            report.Children.Add(graph);
        }
        days.SelectionChanged+=(_,_)=>{if(days.SelectedIndex>=0)Draw();};
        Draw();
    }
}
