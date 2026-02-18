using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Drawing.Imaging;
using System.IO;

namespace PAİNT_PROJESİ
{
    public partial class Form1 : Form
    {
        // =========================
        // 1) TUVAL / ÇİZİM ALANI
        // =========================

        // sanalKagit: Üzerine çizim yaptığımız gerçek "resim" (bitmap).
        // PictureBox sadece bunu ekranda gösteriyor.
        Bitmap sanalKagit;

        // g: sanalKagit bitmap'inin üstüne çizim yapmak için Graphics nesnesi.
        // DrawLine / DrawEllipse / DrawRectangle vs hep bu g ile çalışır.
        Graphics g;


        // =========================
        // 2) MOUSE İLE ÇİZİM KONTROLÜ
        // =========================

        // ciziyorMu: mouse basılı mı? Basılıysa MouseMove'da çizeceğiz.
        bool ciziyorMu = false;

        // ilkNokta: serbest çizimde (kalem/silgi) çizgiyi bir önceki noktadan yeni noktaya çekeriz.
        Point ilkNokta;


        // =========================
        // 3) KALEM / RENK / KALINLIK
        // =========================

        // kalem: çizimi yapan araç (renk + kalınlık + uç şekli vb.).
        Pen kalem;

        // seciliRenk: kullanıcı hangi rengi seçtiyse onu saklarız.
        // Silgiye geçince kaybolmasın diye ayrı değişkende tutuyoruz.
        Color seciliRenk = Color.Black;

        // arkaPlanRengi: tuvalin arka plan rengi.
        Color arkaPlanRengi = Color.White;

        // kalemKalinlik: kalem modunda kullanılacak kalınlık.
        float kalemKalinlik = 5f;

        // silgiKalinlik: silgi modunda kullanılacak kalınlık.
        float silgiKalinlik = 20f;

        // silgiModu: şu an silgi mi açık? ComboBox kalınlığı buna göre kalem/silgi kalınlığına gider.
        bool silgiModu = false;


        // =========================
        // 4) ARAÇLAR (KALEM / ŞEKİLLER)
        // =========================

        // enum Arac: uygulamadaki modları/araçları temsil eder.
        enum Arac { Kalem, Silgi, Cizgi, Dikdortgen, Daire, Ucgen }

        // aktifArac: şu an hangi araç seçili?
        Arac aktifArac = Arac.Kalem;


        // =========================
        // 5) ŞEKİL ÇİZERKEN PREVIEW (ÖNİZLEME)
        // =========================

        // sekilCiziliyor: şekil aracı seçiliyken mouse basılı mı? (preview aktif mi?)
        bool sekilCiziliyor = false;

        // baslangic: şekil çizmeye başladığımız nokta (mouse down noktası).
        Point baslangic;

        // onizlemeKopya: şekil çizimi sırasında her MouseMove'da bitmap'i geri yüklemek için
        // "işlem başlamadan önceki görüntünün kopyası". Böylece şekli sürükledikçe temiz preview olur.
        Bitmap onizlemeKopya;


        // =========================
        // 6) UNDO / REDO (GERİ / İLERİ)
        // =========================

        // undo stack: her işlem öncesi tuvalin kopyasını buraya atıyoruz (Snapshot).
        Stack<Bitmap> undo = new Stack<Bitmap>();

        // redo stack: geri aldığımız işlemleri ileri alabilmek için burada tutuyoruz.
        Stack<Bitmap> redo = new Stack<Bitmap>();


        public Form1()
        {
            InitializeComponent();
        }

        // =========================
        // SNAPSHOT (UNDO İÇİN FOTOĞRAF ÇEK)
        // =========================
        private void Snapshot()
        {
            // Mantık: Bir işlem başlamadan önce mevcut tuvali (bitmap) kopyalayıp undo’ya koyarız.
            // Böylece kullanıcı "geri al" derse bir önceki hale dönebilir.
            undo.Push((Bitmap)sanalKagit.Clone());

            // Yeni bir işlem başladıysa redo geçmişi artık geçersiz olur.
            // Paint'te de böyledir: geri alıp sonra yeni çizim yaparsan ileri alma zinciri sıfırlanır.
            foreach (var b in redo) b.Dispose();
            redo.Clear();
        }

        // =========================
        // FORM LOAD: TUVALİ OLUŞTUR
        // =========================
        private void Form1_Load(object sender, EventArgs e)
        {
            // PictureBox boyutunda bitmap oluştur
            sanalKagit = new Bitmap(pbTuval.Width, pbTuval.Height);

            // o bitmap'in üzerine çizim yapacağımız Graphics
            g = Graphics.FromImage(sanalKagit);

            // Çizim kalitesini artırıyoruz (pürüzsüz)
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;

            // Arka planı belirlenen renge boyuyoruz
            g.Clear(arkaPlanRengi);

            // PictureBox'a görüntüyü veriyoruz
            pbTuval.Image = sanalKagit;

            // Kalemi oluştur
            kalem = new Pen(seciliRenk, kalemKalinlik);

            // Kalem ucu ve birleşim yerleri "round" olursa çizgi daha pürüzsüz görünür
            kalem.StartCap = LineCap.Round;
            kalem.EndCap = LineCap.Round;
            kalem.LineJoin = LineJoin.Round;
        }


        // =========================
        // MOUSE MOVE: ÇİZİM + ŞEKİL PREVIEW
        // =========================
        private void pbTuval_MouseMove(object sender, MouseEventArgs e)
        {
            // Mouse basılı değilse hiçbir şey yapma
            if (!ciziyorMu) return;

            // --- 1) Kalem/Silgi modunda serbest çizim ---
            if (aktifArac == Arac.Kalem || aktifArac == Arac.Silgi)
            {
                // Bir önceki noktadan şu anki noktaya çizgi çek
                g.DrawLine(kalem, ilkNokta, e.Location);

                // Yeni başlangıç noktasını güncelle
                ilkNokta = e.Location;

                // Ekranı yeniden çizdir
                pbTuval.Invalidate();
                return;
            }

            // --- 2) Şekil modunda preview ---
            // Şekil çizimi sırasında amaç: mouse sürükledikçe şekil “canlı” görünsün.
            if (sekilCiziliyor)
            {
                // ÖNEMLİ: Her hareket ettiğinde önce eski görüntüyü geri yükleyip
                // yeni şekli onun üstüne çiziyoruz.
                // Böylece önceki preview çizgileri birikmiyor, temiz görünüm oluyor.

                sanalKagit.Dispose();
                sanalKagit = (Bitmap)onizlemeKopya.Clone();

                g.Dispose();
                g = Graphics.FromImage(sanalKagit);

                // kalite ayarlarını tekrar ver (g yeniden oluştu çünkü)
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;

                // baslangic -> current konum arası preview şekli çiz
                CizSekilPreview(baslangic, e.Location);

                // PictureBox güncellenen bitmap'i göstersin
                pbTuval.Image = sanalKagit;
                pbTuval.Invalidate();
            }
        }


        // =========================
        // MOUSE DOWN: İŞLEM BAŞLAT
        // =========================
        private void pbTuval_MouseDown(object sender, MouseEventArgs e)
        {
            // Her çizim/işlem başlamadan önce Snapshot alıyoruz ki Undo çalışsın
            Snapshot();

            ciziyorMu = true;
            ilkNokta = e.Location;

            // Eğer seçili araç şekilse, preview modunu başlat
            if (aktifArac == Arac.Cizgi || aktifArac == Arac.Dikdortgen || aktifArac == Arac.Daire || aktifArac == Arac.Ucgen)
            {
                sekilCiziliyor = true;
                baslangic = e.Location;

                // Şekil çizmeye başlamadan önce tuvalin kopyasını alıyoruz.
                // MouseMove'da sürekli buna dönüp tekrar çiziyoruz.
                onizlemeKopya = (Bitmap)sanalKagit.Clone();
            }
        }


        // =========================
        // MOUSE UP: İŞLEM BİTİR
        // =========================
        private void pbTuval_MouseUp(object sender, MouseEventArgs e)
        {
            ciziyorMu = false;

            if (sekilCiziliyor)
            {
                // MouseUp'ta artık preview bitti ve son hal kalıcı olmuş oldu.
                sekilCiziliyor = false;

                // kopyayı dispose ederek bellekten temizliyoruz
                onizlemeKopya?.Dispose();
                onizlemeKopya = null;

                pbTuval.Invalidate();
            }
        }


        // =========================
        // RENK BUTONLARI
        // =========================
        private void btnSiyah_Click(object sender, EventArgs e)
        {
            seciliRenk = Color.Black;         // seçili rengi kaydet
            silgiModu = false;                // silgi modundan çık
            kalem.Color = seciliRenk;         // kalemi seçili renge al
            kalem.Width = kalemKalinlik;      // kalınlığı kalem kalınlığına çek
            toolStripComboBox1.SelectedItem = kalemKalinlik.ToString();
        }

        private void btnYesil_Click(object sender, EventArgs e)
        {
            seciliRenk = Color.Green;
            silgiModu = false;
            kalem.Color = seciliRenk;
            kalem.Width = kalemKalinlik;
            toolStripComboBox1.SelectedItem = kalemKalinlik.ToString();
        }

        private void btnMavi_Click(object sender, EventArgs e)
        {
            seciliRenk = Color.Blue;
            silgiModu = false;
            kalem.Color = seciliRenk;
            kalem.Width = kalemKalinlik;
            toolStripComboBox1.SelectedItem = kalemKalinlik.ToString();
        }

        private void btnKırmızı_Click(object sender, EventArgs e)
        {
            seciliRenk = Color.Red;
            silgiModu = false;
            kalem.Color = seciliRenk;
            kalem.Width = kalemKalinlik;
            toolStripComboBox1.SelectedItem = kalemKalinlik.ToString();
        }

        private void btnSari_Click(object sender, EventArgs e)
        {
            seciliRenk = Color.Yellow;
            silgiModu = false;
            kalem.Color = seciliRenk;
            kalem.Width = kalemKalinlik;
            toolStripComboBox1.SelectedItem = kalemKalinlik.ToString();
        }


        // =========================
        // SİLGİ
        // =========================
        private void btnSilgi_Click(object sender, EventArgs e)
        {
            silgiModu = true;             // comboBox kalınlığı artık silgiKalinlik'i değiştirir
            aktifArac = Arac.Silgi;       // araç silgi
            kalem.Color = arkaPlanRengi;  // silgi: arka plan rengiyle boyuyoruz (senin sistemin)
            kalem.Width = silgiKalinlik;  // silgi kalınlığı
            toolStripComboBox1.SelectedItem = silgiKalinlik.ToString();
        }


        // =========================
        // TÜMÜNÜ SİL
        // =========================
        private void btnTumSil_Click(object sender, EventArgs e)
        {
            Snapshot();                 // silmeden önce undo için kaydet
            g.Clear(arkaPlanRengi);     // tüm bitmap'i arka plan rengine boya (her şey silinir)
            pbTuval.Invalidate();
        }


        // =========================
        // PALET (CUSTOM RENK)
        // =========================
        private void btnPalet_Click(object sender, EventArgs e)
        {
            if (colorDialog1.ShowDialog() == DialogResult.OK)
            {
                seciliRenk = colorDialog1.Color; // yeni renk seçildi
                silgiModu = false;               // silgi kapansın
                kalem.Color = seciliRenk;
                kalem.Width = kalemKalinlik;
            }
        }


        // =========================
        // ARKA PLAN RENGİ DEĞİŞTİR
        // =========================
        private void btnArkaPlan_Click(object sender, EventArgs e)
        {
            if (colorDialog1.ShowDialog() == DialogResult.OK)
            {
                Snapshot(); // arka plan değişimi de bir işlemdir, geri alınabilir olmalı

                arkaPlanRengi = colorDialog1.Color;

                // Burada bütün çizimler gider (sen istemiyorum demiştin, bu doğru davranış)
                g.Clear(arkaPlanRengi);

                pbTuval.Invalidate();
            }
        }


        // =========================
        // KAYDET
        // =========================
        private void btnKaydet_Click(object sender, EventArgs e)
        {
            SaveFileDialog kaydet = new SaveFileDialog();
            kaydet.Filter = "PNG Dosyası|*.png|JPG Dosyası|*.jpg";
            if (kaydet.ShowDialog() == DialogResult.OK)
            {
                // sanalKagit zaten canvas olduğu için direk kaydediyoruz
                sanalKagit.Save(kaydet.FileName);
                MessageBox.Show("Başarıyla Kaydedildi!");
            }
        }


        // =========================
        // KALEM MODU (SİLGİDEN ÇIK)
        // =========================
        private void btnKalem_Click(object sender, EventArgs e)
        {
            silgiModu = false;
            aktifArac = Arac.Kalem;

            kalem.Color = seciliRenk;
            kalem.Width = kalemKalinlik;

            toolStripComboBox1.SelectedItem = kalemKalinlik.ToString();
        }


        // =========================
        // ŞEKİL PREVIEW ÇİZİMİ
        // =========================
        private void CizSekilPreview(Point p1, Point p2)
        {
            // p1 ve p2 arasında düzgün bir dikdörtgen alan hesaplıyoruz
            Rectangle r = GetRect(p1, p2);

            // aktif araca göre şekli çiziyoruz
            switch (aktifArac)
            {
                case Arac.Cizgi:
                    g.DrawLine(kalem, p1, p2);
                    break;

                case Arac.Dikdortgen:
                    g.DrawRectangle(kalem, r);
                    break;

                case Arac.Daire:
                    g.DrawEllipse(kalem, r);
                    break;

                case Arac.Ucgen:
                    // üçgeni, r dikdörtgeninin içine oturtuyoruz
                    Point a = new Point(r.Left + r.Width / 2, r.Top);   // üst orta
                    Point b = new Point(r.Left, r.Bottom);             // sol alt
                    Point c = new Point(r.Right, r.Bottom);            // sağ alt
                    g.DrawPolygon(kalem, new[] { a, b, c });
                    break;
            }
        }

        // p1 ve p2’den "sol üst köşe + genişlik/yükseklik" hesaplar
        private Rectangle GetRect(Point p1, Point p2)
        {
            int x = Math.Min(p1.X, p2.X);
            int y = Math.Min(p1.Y, p2.Y);
            int w = Math.Abs(p1.X - p2.X);
            int h = Math.Abs(p1.Y - p2.Y);
            return new Rectangle(x, y, w, h);
        }


        // =========================
        // ŞEKİL TOOLSTRIP BUTONLARI
        // =========================
        private void btnUcgen_Click(object sender, EventArgs e)
        {
            aktifArac = Arac.Ucgen;
            silgiModu = false;
        }

        private void btnKare_Click(object sender, EventArgs e)
        {
            // DİKKAT: burası isimle çelişiyor.
            // btnKare diyorsun ama Arac.Cizgi seçiyorsun. (muhtemelen yanlış)
            aktifArac = Arac.Cizgi;
            silgiModu = false;
        }

        private void btnYuvarlak_Click(object sender, EventArgs e)
        {
            aktifArac = Arac.Daire;
            silgiModu = false;
        }

        private void btnDikdortgen_Click(object sender, EventArgs e)
        {
            aktifArac = Arac.Dikdortgen;
            silgiModu = false;
        }


        // =========================
        // KALINLIK COMBOBOX
        // =========================
        private void toolStripComboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // combobox'ta seçili item varsa al
            var item = toolStripComboBox1.SelectedItem;
            if (item == null) return;

            // güvenli parse (string değilse ya da sayı değilse çalışmaz ama hata da vermez)
            if (!float.TryParse(item.ToString(), out float secilen)) return;

            // silgi modundaysa silgi kalınlığı değişir
            if (silgiModu)
            {
                silgiKalinlik = secilen;
                kalem.Width = silgiKalinlik;
            }
            else // değilse kalem kalınlığı değişir
            {
                kalemKalinlik = secilen;
                kalem.Width = kalemKalinlik;
            }
        }


        // =========================
        // RESİM EKLE (CANVAS'A BAS)
        // =========================
        private void btnResimEkle_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Resimler|*.png;*.jpg;*.jpeg;*.bmp";
                if (ofd.ShowDialog() != DialogResult.OK) return;

                // RESİM EKLEME de bir işlemdir -> Undo çalışsın istiyorsan Snapshot() burada olmalı.
                // (Şu an yok. İstersen ekleriz.)
                // Snapshot();

                using (Image img = Image.FromFile(ofd.FileName))
                {
                    // resmi tuvale sığdırıyoruz
                    g.DrawImage(img, new Rectangle(0, 0, pbTuval.Width, pbTuval.Height));
                }

                pbTuval.Invalidate();
            }
        }


        // =========================
        // UNDO (GERİ AL)
        // =========================
        private void btnGeriAl_Click(object sender, EventArgs e)
        {
            if (undo.Count == 0) return;

            // Şu anki görüntüyü redo'ya koy (ileriye dönebilmek için)
            redo.Push((Bitmap)sanalKagit.Clone());

            // Undo'dan bir önceki görüntüyü alıp tuval yapıyoruz
            sanalKagit.Dispose();
            sanalKagit = undo.Pop();

            // Graphics eski bitmap'e bağlıydı, yeni bitmap için yeniden oluşturmak şart
            g.Dispose();
            g = Graphics.FromImage(sanalKagit);

            // kalite ayarları tekrar
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;

            // ekrana bas
            pbTuval.Image = sanalKagit;
            pbTuval.Invalidate();
        }


        // =========================
        // REDO (İLERİ AL)
        // =========================
        private void btnİleriAl_Click(object sender, EventArgs e)
        {
            if (redo.Count == 0) return;

            // Şu anki görüntüyü undo'ya koy (geri tekrar alabilmek için)
            undo.Push((Bitmap)sanalKagit.Clone());

            // Redo'dan bir sonraki görüntüyü al
            sanalKagit.Dispose();
            sanalKagit = redo.Pop();

            // Graphics'i yeni bitmap'e bağla
            g.Dispose();
            g = Graphics.FromImage(sanalKagit);

            // kalite ayarları tekrar
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;

            // ekrana bas
            pbTuval.Image = sanalKagit;
            pbTuval.Invalidate();
        }
    }
}
