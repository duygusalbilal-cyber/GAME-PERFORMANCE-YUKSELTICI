using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

using System.Drawing.Drawing2D;
using System.Net.NetworkInformation;

class Dashboard : Form {
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out] ulong[] buffer);
    static readonly Color Mint = Color.FromArgb(91,235,195);
    static readonly Color PanelColor = Color.FromArgb(30,39,57);
    readonly ComboBox apps = new(){Width=480,DropDownStyle=ComboBoxStyle.DropDownList};
    readonly Label status=new(), details=new();
    readonly List<float> graph=new();
    readonly List<float> memory=new(); 
    readonly TextBox search=new(){PlaceholderText="Oyun veya uygulama ara"};
    readonly List<App> windows=new();
    double free, capacity;
    readonly Stopwatch session=Stopwatch.StartNew();
    string net="Ölçüm bekleniyor", netInfo="Cloudflare  •  1.1.1.1";
    readonly List<float> recording=new();
    string[] reports={"A    Henüz kayıt yok","B    Henüz kayıt yok"};
    int slot=-1;
    Button boost=null!,undo=null!,test=null!,recordA=null!,recordB=null!;
    readonly Panel board=new Surface();
    class Surface:Panel {public Surface(){DoubleBuffered=true;}}
    readonly System.Windows.Forms.Timer timer=new(){Interval=1000};
    readonly StringBuilder log=new("time,cpu_percent,memory_percent,target_pid,working_set_mb\r\n");
    long idle,total;
    Process? active;
    ProcessPriorityClass previous;
    record App(int Id,long Started,string Title){
        public override string ToString()=>Title;
    }
    void RefreshList(){
        windows.Clear();
        foreach(var p in Process.GetProcesses().OrderBy(p=>p.Id)){
            using(p) try{
                if(p.Id!=Environment.ProcessId && p.MainWindowHandle!=IntPtr.Zero)
                    windows.Add(new App(p.Id,p.StartTime.Ticks,$"{p.ProcessName}  ·  {p.Id}   {p.MainWindowTitle}"));
            }catch(Exception){}
        }
        Filter();
    }
    void Filter(){
        apps.Items.Clear();
        foreach(var a in windows.Where(a=>a.Title.Contains(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)).OrderBy(a=>a.Title))
            apps.Items.Add(a);
        apps.Text="";
        apps.SelectedIndex=-1;
        status.Text=apps.Items.Count==0?"Eşleşme yok. Oyunu açıp listeyi yenile.":$"{apps.Items.Count} pencere bulundu.";
        Sync();
    }
    void Sample(){
        if(!GetSystemTimes(out var i,out var k,out var u)) return;
        var m=new ulong[8]; m[0]=64;
        if(!GlobalMemoryStatusEx(m)) return;
        var delta=k+u-total;
        var cpu=delta>0?Math.Clamp(100f*(1-(i-idle)/(float)delta),0,100):0;
        idle=i;total=k+u;
        var ram=m[0]>>32;
        free=m[2]/1073741824.0; capacity=m[1]/1073741824.0;
        memory.Add(ram); if(memory.Count>90)memory.RemoveAt(0);
        if(slot>=0){
            recording.Add(cpu);
            if(recording.Count==30){
                reports[slot]=$"{(slot==0 ? "A" : "B")}    Ort. %{recording.Average():0.0}    Zirve %{recording.Max():0}";
                slot=-1; Sync();
            }
        }
        graph.Add(cpu); if(graph.Count>90) graph.RemoveAt(0);
        board.Invalidate();
        long mb=0;
        try{
            if(active?.HasExited==true) Restore();
            if(active!=null){active.Refresh();mb=active.WorkingSet64/1048576;}
            details.Text=active==null?"Seçilen uygulamanın CPU önceliğini değiştir.":$"{active.ProcessName}   •   {mb} MB   •   {active.PriorityClass}";
        }catch(Exception){details.Text="İşlem bilgisi alınamadı.";}
        if(log.Length<4000000) log.AppendLine(FormattableString.Invariant($"{DateTime.Now:O},{cpu:0.0},{ram},{active?.Id},{mb}"));
    }
    bool Restore(){
        if(active==null)return true;
        try{
            if(!active.HasExited && active.PriorityClass==ProcessPriorityClass.AboveNormal)
                active.PriorityClass=previous;
            active.Dispose(); active=null; apps.Enabled=true;Sync();
            status.Text="Oturum sona erdi.";return true;
        }catch(Exception e){status.Text=e.Message;return false;}
    }
    void Boost(){
        if(active!=null || apps.SelectedItem is not App a)return;
        Process? p=null;
        try{
            p=Process.GetProcessById(a.Id);
            if(p.StartTime.Ticks!=a.Started)throw new Exception("Listeyi yenileyin.");
            previous=p.PriorityClass;
            if(previous is ProcessPriorityClass.High or ProcessPriorityClass.RealTime or ProcessPriorityClass.AboveNormal)
                throw new Exception("Öncelik zaten yüksek.");
            p.PriorityClass=ProcessPriorityClass.AboveNormal;
            active=p;apps.Enabled=false;Sync();status.Text="CPU önceliği normalin üzerine çıkarıldı.";
        }catch(Exception e){p?.Dispose();status.Text=e.Message;}
    }

    static Color C(int rgb)=>Color.FromArgb(255,Color.FromArgb(rgb));
    static readonly Color dim=C(0xA2B2CC),violet=C(0xAC98FF),blue=C(0x62BEFF);
    static GraphicsPath Round(int x,int y,int w,int h,int r=18){
        var p=new GraphicsPath();
        int d=r*2;
        p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
        p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    void PaintBoard(Graphics g){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        void Txt(string s,int x,int y,int size,Color color,bool bold=false){
            using var font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            using var brush=new SolidBrush(color);g.DrawString(s,font,brush,x,y);
        }
        void Card(int x,int y,int w,int h,Color tint){
            using var path=Round(x,y,w,h);
            using var fill=new LinearGradientBrush(new Rectangle(x,y,w,h),C(0x192338),C(0x11192A),45);
            using var edge=new Pen(Color.FromArgb(55,tint));
            g.FillPath(fill,path);g.DrawPath(edge,path);
        }
        using var pulse=new Pen(Mint,5){LineJoin=LineJoin.Round};
        g.DrawLines(pulse,new Point[]{new(29,43),new(40,43),new(49,22),new(59,60),new(68,39),new(79,39)});
        Txt("PulseDesk",88,18,30,Color.White,true);
        Txt("2.0",244,30,14,Mint,true);
        Txt("●   CANLI     /     "+session.Elapsed.ToString(@"hh\:mm\:ss"),362,30,14,Mint,true);
        void Meter(int x,string label,string value,string hint,float level,Color color){
            Card(x,85,334,137,color);
            Txt(label,x+19,102,15,color,true);Txt(value,x+17,126,34,Color.White,true);
            Txt(hint,x+19,184,14,dim);
            using var bg=new Pen(C(0x303D56),10);
            using var pen=new Pen(color,10){StartCap=LineCap.Round,EndCap=LineCap.Round};
            g.DrawArc(bg,x+219,109,88,88,135,270);
            if(level>0)g.DrawArc(pen,x+219,109,88,88,135,270*level/100);
            Txt("%"+level.ToString("0"),x+240,141,17,color,true);
        }
        var cpu=graph.LastOrDefault();var ram=memory.LastOrDefault();
        Meter(24,"İŞLEMCİ",$"%{cpu:0}",$"{Environment.ProcessorCount} mantıksal çekirdek",cpu,Mint);
        Meter(374,"BELLEK",$"{capacity-free:0.0} GB",$"{capacity:0.0} GB toplam RAM",ram,violet);
        Meter(724,"BOŞ BELLEK",$"{free:0.0} GB",ram>=85?"Bellek yükü yüksek":"Kullanılabilir RAM",100-ram,blue);
        Card(24,239,574,277,blue);
        Txt("Sistem yükü",44,256,21,Color.White,true);
        Txt("●  CPU",366,261,14,Mint,true);Txt("●  RAM",455,261,14,violet,true);
        using var grid=new Pen(C(0x2D3950));
        for(int j=0;j<5;j++){
            int y=307+j*37;g.DrawLine(grid,85,y,574,y);Txt("%"+(100-25*j),41,y-9,12,dim);
        }
        void Plot(List<float> data,Color c){
            if(data.Count==0)return;
            var pts=data.Select((v,i)=>new PointF(574-(data.Count-1-i)*489f/89,455-v*1.48f)).ToArray();
            using var line=new Pen(c,2.6f){LineJoin=LineJoin.Round};
            if(pts.Length>1){
                using var shade=new LinearGradientBrush(new Rectangle(85,305,489,152),Color.FromArgb(70,c),Color.FromArgb(0,c),90);
                g.FillPolygon(shade,pts.Concat(new[]{new PointF(574,455),new PointF(pts[0].X,455)}).ToArray());
                g.DrawLines(line,pts);
            }
            using var dot=new SolidBrush(c);g.FillEllipse(dot,570,pts[^1].Y-4,8,8);
        }
        Plot(memory,violet);Plot(graph,Mint);
        Txt("Son 90 örnek",44,476,14,dim);
        if(graph.Count>0)Txt($"CPU ort. %{graph.Average():0}     /     Zirve %{graph.Max():0}",315,476,14,dim);
        Card(614,239,444,277,Mint);Txt("Oyun kontrolü",634,256,21,Color.White,true);Txt("Uygulama ara",910,263,14,dim);
        Card(24,533,574,173,violet);Txt("CPU karşılaştırması",44,548,20,Color.White,true);
        Txt("A ve B için aynı oyun sahnesinde 30’ar örnek kaydet.",44,580,14,dim);
        for(int j=0;j<2;j++)Txt(j==slot?$"Kaydediliyor   {recording.Count} / 30":reports[j],44+j*272,610,15,j==0?Mint:violet,true);
        Card(614,533,444,173,blue);Txt("Ağ gecikmesi",634,548,20,Color.White,true);
        Txt(net,634,583,18,blue,true);Txt(netInfo,634,611,14,dim);
        Txt("Öncelik normal çıkışta geri alınır.  •  CPU kullanımı tek başına FPS artışını göstermez.",25,723,14,dim);
    }
    void Sync(){
        search.Enabled=active==null;
        boost.Enabled=active==null && apps.SelectedIndex>=0;
        undo.Enabled=active!=null;
        recordA.Enabled=recordB.Enabled=slot<0;
        board.Invalidate();
    }
    async Task PingTest(){
        test.Enabled=false;
        var times=new List<long>();
        using var ping=new Ping();
        try{
            for(int i=0;i<8;i++){
                net=$"Ölçülüyor   {i+1} / 8"; board.Invalidate();
                var reply=await ping.SendPingAsync("1.1.1.1",1200);
                if(reply.Status==IPStatus.Success)times.Add(reply.RoundtripTime);
                await Task.Delay(250);
            }
            net=times.Count==0?"Yanıt alınamadı":$"Ort. {times.Average():0.0} ms    •    {times.Min()} – {times.Max()} ms";
            netInfo=$"1.1.1.1    /    {times.Count} yanıt    /    {8-times.Count} yanıtsız";
        }catch(Exception){net="ICMP testi yapılamadı";}
        finally{if(!IsDisposed){test.Enabled=true;board.Invalidate();}}
    }
    public Dashboard(){
        Text="PulseDesk   /   Performans merkezi";AutoScaleMode=AutoScaleMode.None;
        Font=new Font("Segoe UI",15,GraphicsUnit.Pixel);BackColor=C(0x090F1D);ForeColor=Color.White;
        StartPosition=FormStartPosition.CenterScreen; AutoScroll=true;
        ClientSize=new Size(1082,762);
        board.Size=ClientSize;
        Controls.Add(board);board.Paint+=(_,e)=>PaintBoard(e.Graphics);
        Resize+=(_,_)=>board.Location=new Point(Math.Max(0,(ClientSize.Width-board.Width)/2),Math.Max(0,(ClientSize.Height-board.Height)/2));
        void Place(Control c,int x,int y,int w,int h){
            c.SetBounds(x,y,w,h);board.Controls.Add(c);
        }
        Button Btn(string s,int x,int y,int w,Action fn,bool main=false){
            var b=new Button{Text=s,FlatStyle=FlatStyle.Flat,BackColor=main?Mint:C(0x273650),ForeColor=main?BackColor:Color.White,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;b.Click+=(_,_)=>fn();Place(b,x,y,w,39);
            using var shape=Round(0,0,w,39,10);b.Region=new Region(shape);return b;
        }
        void Open(string uri){
            try{Process.Start(new ProcessStartInfo(uri){UseShellExecute=true});}catch(Exception e){status.Text=e.Message;}
        }
        Btn("Oyun modu",608,21,134,()=>Open("ms-settings:gaming-gamemode"));
        Btn("Grafik ayarları",752,21,148,()=>Open("ms-settings:display-advancedgraphics"));
        Btn("CSV kaydet",910,21,148,()=>{
            using var d=new SaveFileDialog{Filter="CSV|*.csv",FileName="PulseDesk.csv"};
            if(d.ShowDialog()==DialogResult.OK)try{File.WriteAllText(d.FileName,log.ToString());status.Text="Kaydedildi.";}catch(Exception e){status.Text=e.Message;}
        });
        search.BackColor=apps.BackColor=C(0x273650);search.ForeColor=apps.ForeColor=Color.White;
        search.BorderStyle=BorderStyle.FixedSingle;
        Place(search,638,299,292,32);search.TextChanged+=(_,_)=>Filter();
        Btn("Yenile",940,292,94,()=>{if(active==null)RefreshList();else status.Text="Önce etkin oturumu bitir.";});
        apps.DrawMode=DrawMode.OwnerDrawFixed;apps.ItemHeight=25;
        apps.DrawItem+=(_,e)=>{
            var selected=e.State.HasFlag(DrawItemState.Selected);
            using var b=new SolidBrush(selected?C(0x38516C):C(0x273650));
            e.Graphics.FillRectangle(b,e.Bounds);
            string title=e.Index<0?"Listeden pencere seç":apps.Items[e.Index]!.ToString()!;
            TextRenderer.DrawText(e.Graphics,title,Font,e.Bounds,Color.White,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        };
        apps.FlatStyle=FlatStyle.Flat;apps.DropDownWidth=580;
        Place(apps,638,340,396,31);apps.SelectedIndexChanged+=(_,_)=>Sync();
        foreach(var l in new[]{details,status}){l.AutoEllipsis=true;l.BackColor=C(0x151E31);l.ForeColor=dim;l.Font=new Font("Segoe UI",14,GraphicsUnit.Pixel);}
        Place(details,638,377,396,25);Place(status,638,464,396,44);status.ForeColor=Mint;
        boost=Btn("Önceliği artır",638,411,232,Boost,true);
        undo=Btn("Geri al",882,411,152,()=>Restore());
        void Capture(int n){slot=n;recording.Clear();Sync();}
        recordA=Btn("A ölçümünü başlat",48,649,252,()=>Capture(0));
        recordB=Btn("B ölçümünü başlat",320,649,252,()=>Capture(1));
        test=Btn("Gecikmeyi ölç",638,649,396,async()=>await PingTest());
        RefreshList();Sample();graph.Clear();memory.Clear();log.Length=log.ToString().IndexOf('\n')+1;
        timer.Tick+=(_,_)=>Sample(); timer.Start();
        FormClosing+=(_,e)=>{if(!Restore() && MessageBox.Show("Öncelik geri alınamadı. Yine de çıkılsın mı?","PulseDesk",MessageBoxButtons.YesNo)!=DialogResult.Yes)e.Cancel=true;};
    }
    [STAThread] static int Main(string[] args){
        ApplicationConfiguration.Initialize();
        using var d=new Dashboard();
        if(args.Contains("--test")){
            d.StartPosition=FormStartPosition.Manual;d.Location=new Point(-10000,-10000);d.ShowInTaskbar=false;d.Show();d.timer.Stop();
            d.slot=0;
            for(int i=0;i<30;i++){if(args.Contains("--preview"))Thread.Sleep(500);d.Sample();}
            using var img=new Bitmap(d.board.Width,d.board.Height);
            d.board.DrawToBitmap(img,d.board.ClientRectangle);
            if(args.Contains("--preview"))img.Save("preview.png");
            return d.graph.Count==30 && d.memory.Count==30 && d.slot==-1 && d.test.Visible && !d.boost.Enabled?0:1;
        }
        Application.Run(d);return 0;
    }
}



