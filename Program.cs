using System.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Data.Sqlite;

namespace Stok;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        System.Globalization.CultureInfo.CurrentCulture=new System.Globalization.CultureInfo("tr-TR");
        ApplicationConfiguration.Initialize();
        try
        {
            using var depo = new Depo();
            Application.Run(new AnaForm(depo));
        }
        catch(Exception ex) { MessageBox.Show(ex.Message,"Başlatma hatası"); }
    }
}

internal sealed class AnaForm : XtraForm
{
    readonly Depo depo;
    readonly GridControl tablo = new() { Dock=DockStyle.Fill };
    readonly GridView liste;
    readonly Label[] kartlar=new Label[4];
    readonly TextBox ara=new() { Width=270,PlaceholderText="Ürün veya kategori ara…",Margin=new Padding(0,7,16,0) };
    readonly CheckBox kritik=new() { Text="Yalnızca kritik stok",AutoSize=true,Margin=new Padding(0,10,24,0) };
    DataTable tum=new();
    readonly NumericUpDown adet = new() { Minimum=1,Maximum=1000000,Width=85,Value=1 };
    public AnaForm(Depo depo)
    {
        this.depo=depo;
        Text="Kalem • Kırtasiye stok takibi";
        StartPosition=FormStartPosition.CenterScreen;
        MinimumSize=new Size(980,560);
        Size=new Size(1190,690);
        liste=Gorunum(tablo);
        liste.OptionsSelection.EnableAppearanceFocusedCell=false;
        liste.OptionsView.ShowIndicator=false;
        liste.ColumnPanelRowHeight=40;
        liste.RowHeight=40;
        liste.RowCellStyle+=(_,e)=>{
            if(e.Column.FieldName!="Durum" || e.RowHandle<0) return;
            bool az=Convert.ToString(e.CellValue)=="Kritik";
            e.Appearance.BackColor=az?Color.MistyRose:Color.Honeydew;
            e.Appearance.ForeColor=az?Color.DarkRed:Color.DarkGreen;
        };
        var baslik=new Label { Dock=DockStyle.Top, Height=56,Text="  Kalem    /    Stok yönetimi",
            TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",15,FontStyle.Bold),
            BackColor=Color.FromArgb(21,40,67), ForeColor=Color.White };
        var ozet=new TableLayoutPanel { Dock=DockStyle.Top,Height=95,ColumnCount=4,RowCount=1,
            Padding=new Padding(10,8,10,4),BackColor=Color.WhiteSmoke };
        Color[] renk={Color.FromArgb(39,75,145),Color.FromArgb(164,53,60),
            Color.FromArgb(10,104,96),Color.FromArgb(87,64,143)};
        for(int i=0;i<4;i++)
        {
            ozet.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
            kartlar[i]=new Label { Dock=DockStyle.Fill, Padding=new Padding(14,0,0,0),
                Font=new Font("Segoe UI",11,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft,
                ForeColor=Color.White,BackColor=renk[i],AutoEllipsis=true };
            ozet.Controls.Add(kartlar[i],i,0);
        }
        var filtre=new FlowLayoutPanel { Dock=DockStyle.Top,Height=54,Padding=new Padding(15,6,0,0) };
        ara.TextChanged+=(_,_)=>Filtrele();
        kritik.CheckedChanged+=(_,_)=>Filtrele();
        filtre.Controls.Add(ara);
        filtre.Controls.Add(kritik);
        foreach(string tip in new[]{"Excel","PDF"})
        {
            var aktar=new SimpleButton { Text=tip+" aktar",Width=102,Height=31 };
            aktar.Click+=(_,_)=>Dene(()=>Aktar(tip));
            filtre.Controls.Add(aktar);
        }
        var menu=new FlowLayoutPanel { Dock=DockStyle.Top,Height=62,Padding=new Padding(12,10,0,0),AutoScroll=true };
        void Ekle(string ad,Action islem)
        {
            var buton=new SimpleButton { Text=ad, Width=105, Height=32 };
            buton.Click+=(_,_)=>Dene(islem);
            menu.Controls.Add(buton);
        }
        Ekle("+ Yeni ürün",()=>Duzenle(null));
        Ekle("Düzenle",()=>Duzenle(Sec()));
        Ekle("Sil",Sil);
        menu.Controls.Add(new Label { Text="Adet",AutoSize=true,Margin=new Padding(16,11,4,0) });
        adet.Margin=new Padding(3,8,10,0);
        menu.Controls.Add(adet);
        Ekle("Stok girişi",()=>Hareket(1));
        Ekle("Stok çıkışı",()=>Hareket(-1));
        Ekle("Geçmiş",Gecmis);
        Controls.Add(tablo);
        Controls.Add(filtre);
        Controls.Add(menu);
        Controls.Add(ozet);
        Controls.Add(baslik);
        Yenile();
    }
    static GridView Gorunum(GridControl grid)
    {
        var view=new GridView(grid);
        grid.MainView=view;
        view.OptionsBehavior.Editable=false;
        view.OptionsView.ShowGroupPanel=false;
        view.OptionsView.EnableAppearanceEvenRow=true;
        view.RowHeight=32;
        return view;
    }
    void Dene(Action islem)
    {
        try { islem(); }
        catch(SqliteException ex) when(ex.SqliteExtendedErrorCode==2067)
        { XtraMessageBox.Show("Bu ürün zaten kayıtlı."); }
        catch(SqliteException ex) when(ex.SqliteExtendedErrorCode==1811)
        { XtraMessageBox.Show("Çıkış için yeterli stok yok."); }
        catch(Exception ex) { XtraMessageBox.Show(ex.Message,"İşlem tamamlanamadı"); }
    }
    void Yenile(long? id=null)
    {
        tum=depo.Liste();
        var satirlar=tum.AsEnumerable();
        decimal deger=satirlar.Sum(r=>(decimal)r["Değer"]);
        decimal kar=satirlar.Sum(r=>(decimal)r["Potansiyel"]);
        kartlar[0].Text=$"Ürün çeşidi\n{tum.Rows.Count}";
        kartlar[1].Text=$"Kritik stok\n{tum.Select("Durum='Kritik'").Length}";
        kartlar[2].Text=$"Stok maliyeti\n{deger:N2} TL";
        kartlar[3].Text=$"Potansiyel brüt kâr\n{kar:N2} TL";
        Filtrele();
        if(id.HasValue) liste.FocusedRowHandle=liste.LocateByValue("Id",id.Value);
    }
    void Filtrele()
    {
        var sonuc=tum.Clone();
        foreach(DataRow r in tum.Rows)
        {
            if(kritik.Checked && (string)r["Durum"]!="Kritik") continue;
            string metin=$"{r["Ürün"]} {r["Kategori"]}";
            if(metin.Contains(ara.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)) sonuc.ImportRow(r);
        }
        tablo.DataSource=sonuc;
        foreach(string alan in new[]{"Alış","Satış","Değer","Potansiyel"})
        {
            var kolon=liste.Columns[alan];
            if(kolon==null) continue;
            kolon.DisplayFormat.FormatType=DevExpress.Utils.FormatType.Numeric;
            kolon.DisplayFormat.FormatString="n2";
            kolon.Caption=(alan=="Potansiyel"?"Olası kâr":alan)+" (TL)";
        }
    }
    void Aktar(string tip)
    {
        if(liste.DataRowCount==0) throw new InvalidOperationException("Listede aktarılacak ürün yok.");
        bool excel=tip=="Excel";
        using var secim=new SaveFileDialog { Filter=excel?"Excel|*.xlsx":"PDF|*.pdf",
            FileName=$"Stok-{DateTime.Today:yyyy-MM-dd}",DefaultExt=excel?"xlsx":"pdf" };
        if(secim.ShowDialog(this)!=DialogResult.OK) return;
        if(excel) tablo.ExportToXlsx(secim.FileName);
        else tablo.ExportToPdf(secim.FileName);
        XtraMessageBox.Show("Liste kaydedildi.");
    }
    DataRow Sec() => liste.GetFocusedDataRow() ?? throw new InvalidOperationException("Önce bir ürün seç.");
    void Hareket(int yon)
    {
        var satir=Sec();
        long id=Convert.ToInt64(satir["Id"]);
        depo.Isle(id,yon*(int)adet.Value);
        adet.Value=1;
        Yenile(id);
    }
    void Sil()
    {
        var r=Sec();
        if(XtraMessageBox.Show($"{r["Ürün"]} ve tüm stok geçmişi silinsin mi?","Kalıcı silme",
            MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
        depo.Sil(Convert.ToInt64(r["Id"]));
        Yenile();
    }
    void Gecmis()
    {
        var r=Sec();
        using var f=new XtraForm { Text="Stok geçmişi • "+r["Ürün"],Size=new Size(600,400),StartPosition=FormStartPosition.CenterParent };
        var grid=new GridControl { Dock=DockStyle.Fill };
        Gorunum(grid);
        f.Controls.Add(grid);
        grid.DataSource=depo.Gecmis(Convert.ToInt64(r["Id"]));
        f.ShowDialog(this);
    }
    void Duzenle(DataRow? r)
    {
        long? id=r==null ? null : Convert.ToInt64(r["Id"]);
        using var f=new XtraForm { Text=r==null?"Yeni ürün":"Ürünü düzenle",ClientSize=new Size(430,345),
            FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,StartPosition=FormStartPosition.CenterParent };
        var ad=new TextEdit { Text=r?["Ürün"].ToString()??"" };
        var tur=new System.Windows.Forms.ComboBox { DropDownStyle=ComboBoxStyle.DropDownList,
            DisplayMember="Ad",ValueMember="Id",DataSource=depo.Kategoriler() };
        var esik=new NumericUpDown { Maximum=1000000,Value=r==null?5:Convert.ToDecimal(r["Eşik"]) };
        void Alan(string etiket,Control kontrol,int y)
        {
            f.Controls.Add(new Label { Left=20,Top=y+3,Width=110,Text=etiket });
            kontrol.SetBounds(135,y,265,26);
            f.Controls.Add(kontrol);
        }
        Alan("Ürün adı",ad,20);
        Alan("Kategori",tur,64);
        Alan("Kritik eşik",esik,108);
        NumericUpDown Fiyat(string alan,int y)
        {
            var n=new NumericUpDown { DecimalPlaces=2,Maximum=99999999,ThousandsSeparator=true,
                Value=r==null?0:Convert.ToDecimal(r[alan]) };
            Alan(alan+" (TL)",n,y);
            return n;
        }
        var alis=Fiyat("Alış",152);
        var satis=Fiyat("Satış",196);
        f.Shown+=(_,_)=>tur.SelectedIndex=r==null ? -1 : tur.FindStringExact(r["Kategori"].ToString()!);
        var tahmin=new SimpleButton { Text="Kategori öner (YZ)",Left=135,Top=240,Width=165,Height=30 };
        tahmin.Click+=(_,_)=>Dene(()=>{
            var model=new KategoriModeli();
            foreach(DataRow satir in depo.Liste().Rows)
                if(Convert.ToInt64(satir["Id"])!=id) model.Ogren((string)satir["Ürün"],(string)satir["Kategori"]);
            ISiniflandirici siniflandirici=model;
            var sonuc=siniflandirici.Tahmin(ad.Text);
            if(sonuc==null) XtraMessageBox.Show("Benzer örnek bulunamadı. Kategoriyi elle seç.");
            else tur.SelectedIndex=tur.FindStringExact(sonuc);
        });
        var kaydet=new SimpleButton { Text="Kaydet",Left=285,Top=290,Width=115,Height=34 };
        kaydet.Click+=(_,_)=>Dene(()=>{
            if(tur.SelectedValue==null) throw new ArgumentException("Kategori seç.");
            depo.Kaydet(id,ad.Text,Convert.ToInt64(tur.SelectedValue),(int)esik.Value,alis.Value,satis.Value);
            f.DialogResult=DialogResult.OK;
        });
        f.Controls.Add(tahmin);
        f.Controls.Add(kaydet);
        f.AcceptButton=kaydet;
        if(f.ShowDialog(this)==DialogResult.OK) Yenile(id);
    }
}
