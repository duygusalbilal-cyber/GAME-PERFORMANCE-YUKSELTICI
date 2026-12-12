using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

class Dashboard : Form {
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out] ulong[] buffer);
    static readonly Color Mint = Color.FromArgb(91,235,195);
    static readonly Color PanelColor = Color.FromArgb(30,39,57);
    readonly ComboBox apps = new(){Width=480,DropDownStyle=ComboBoxStyle.DropDownList};
    readonly Label stats=new(), status=new(), details=new();
    readonly List<float> graph=new();
    readonly Panel chart=new(){Width=744,Height=135,BackColor=PanelColor};
    readonly System.Windows.Forms.Timer timer=new(){Interval=1000};
    readonly StringBuilder log=new("time,cpu_percent,memory_percent,target_pid,working_set_mb\r\n");
    long idle,total;
    Process? active;
    ProcessPriorityClass previous;
    record App(int Id,long Started,string Title){
        public override string ToString()=>Title;
    }
    void RefreshList(){
        var selected=apps.SelectedItem;
        apps.Items.Clear();
        foreach(var p in Process.GetProcesses().OrderBy(p=>p.Id)){
            using(p) try{
                if(p.Id!=Environment.ProcessId && p.MainWindowHandle!=IntPtr.Zero)
                    apps.Items.Add(new App(p.Id,p.StartTime.Ticks,$"{p.ProcessName}  ·  {p.Id}   {p.MainWindowTitle}"));
            }catch(Exception){}
        }
        if(selected!=null) apps.SelectedItem=selected;
        if(apps.SelectedIndex<0 && apps.Items.Count>0) apps.SelectedIndex=0;
    }
    void Sample(){
        if(!GetSystemTimes(out var i,out var k,out var u)) return;
        var m=new ulong[8]; m[0]=64;
        if(!GlobalMemoryStatusEx(m)) return;
        var delta=k+u-total;
        var cpu=delta>0?Math.Clamp(100f*(1-(i-idle)/(float)delta),0,100):0;
        idle=i;total=k+u;
        var ram=m[0]>>32;
        stats.Text=$"CPU   {cpu:0}%        RAM   {ram}%        BOŞ BELLEK   {m[2]/1073741824.0:0.0} GB";
        graph.Add(cpu); if(graph.Count>90) graph.RemoveAt(0);
        chart.Invalidate();
        long mb=0;
        try{
            if(active?.HasExited==true) Restore();
            if(active!=null){active.Refresh();mb=active.WorkingSet64/1048576;}
            details.Text=active==null?"Dengeli  /  Oyun veya emülatör penceresini seçin.":$"{active.ProcessName}   •   {mb} MB   •   {active.PriorityClass}";
        }catch(Exception){details.Text="İşlem bilgisi alınamadı.";}
        if(log.Length<4000000) log.AppendLine(FormattableString.Invariant($"{DateTime.Now:O},{cpu:0.0},{ram},{active?.Id},{mb}"));
    }
    bool Restore(){
        if(active==null)return true;
        try{
            if(!active.HasExited && active.PriorityClass==ProcessPriorityClass.AboveNormal)
                active.PriorityClass=previous;
            active.Dispose(); active=null; apps.Enabled=true;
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
            active=p;apps.Enabled=false;status.Text="CPU önceliği normalin üzerine çıkarıldı.";
        }catch(Exception e){p?.Dispose();status.Text=e.Message;}
    }
    public Dashboard(){
        Text="PulseDesk  /  Oyun performansı";ClientSize=new Size(810,570);
        Font=new Font("Segoe UI",11);BackColor=Color.FromArgb(14,19,30);ForeColor=Color.White;
        StartPosition=FormStartPosition.CenterScreen;AutoScroll=true;
        void Place(Control c,int x,int y){c.Location=new Point(x,y);Controls.Add(c);}
        void Line(Label l,string s,int y,int size,Color color){
            l.Text=s;l.Size=new Size(750,44);l.Font=new Font(Font.FontFamily,size,FontStyle.Bold);l.ForeColor=color;Place(l,32,y);
        }
        void Btn(string s,int x,int y,Action fn,bool main=false){
            var b=new Button{Text=s,Width=173,Height=44,FlatStyle=FlatStyle.Flat,BackColor=main?Mint:PanelColor,ForeColor=main?BackColor:Color.White};
            b.FlatAppearance.BorderSize=0;b.Click+=(_,_)=>fn();Place(b,x,y);
        }
        Line(new(),"PULSE   /   PC",22,21,Mint);
        Line(stats,"",83,16,Color.White);Place(chart,32,132);
        chart.Paint+=(_,e)=>{
            for(int j=1;j<5;j++)e.Graphics.DrawLine(Pens.DarkSlateGray,0,j*27,744,j*27);
            using var pen=new Pen(Mint,3);
            for(int j=1;j<graph.Count;j++)e.Graphics.DrawLine(pen,743-(graph.Count-j)*8,133-graph[j-1]*1.3f,751-(graph.Count-j)*8,133-graph[j]*1.3f);
            e.Graphics.DrawString("CPU   /   90 sn",Font,Brushes.White,10,6);
        };
        Line(details,"",285,12,Mint);apps.Width=550;Place(apps,32,337);
        Btn("Listeyi yenile",603,329,()=>{if(active==null)RefreshList();});
        Btn("Önceliği artır",32,396,Boost,true);Btn("Geri al",222,396,()=>Restore());
        Btn("CSV kaydet",412,396,()=>{
            using var d=new SaveFileDialog{Filter="CSV|*.csv",FileName="PulseDesk.csv"};
            if(d.ShowDialog()==DialogResult.OK)try{File.WriteAllText(d.FileName,log.ToString());status.Text="Kaydedildi.";}catch(Exception e){status.Text=e.Message;}
        });
        Btn("Grafik ayarları",603,396,()=>{try{Process.Start(new ProcessStartInfo("ms-settings:display-advancedgraphics"){UseShellExecute=true});}catch(Exception e){status.Text=e.Message;}});
        Line(status,"",465,11,Color.White);
        Line(new(),"Öncelik değişikliği normal çıkışta geri alınır. FPS artışı donanıma ve yüke bağlıdır.",510,10,Color.LightGray);
        RefreshList();Sample();graph.Clear();log.Length=log.ToString().IndexOf('\n')+1;
        timer.Tick+=(_,_)=>Sample(); timer.Start();
        FormClosing+=(_,e)=>{if(!Restore() && MessageBox.Show("Öncelik geri alınamadı. Yine de çıkılsın mı?","PulseDesk",MessageBoxButtons.YesNo)!=DialogResult.Yes)e.Cancel=true;};
    }
    [STAThread] static int Main(string[] args){
        ApplicationConfiguration.Initialize();
        using var d=new Dashboard();
        if(args.Contains("--test")){d.Sample();return d.graph.Count==1?0:1;}
        Application.Run(d);return 0;
    }
}
