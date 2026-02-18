using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing.Imaging;
using System.IO;
using System.Drawing.Drawing2D;

namespace PAİNT_PROJESİ
{
    public partial class Form1 : Form
    {
        Bitmap sanalKagit;
        Graphics g;
        bool ciziyorMu = false;
        Point ilkNokta;
        Pen kalem;
        Color seciliRenk = Color.Black;
        Color arkaPlanRengi = Color.White;
        float kalemKalinlik = 5f;
        float silgiKalinlik = 20f;
        bool silgiModu = false;
        enum Arac { Kalem, Silgi, Cizgi, Dikdortgen, Daire, Ucgen }
        Arac aktifArac = Arac.Kalem;
        bool sekilCiziliyor = false;
        Point baslangic;
        Bitmap onizlemeKopya;
        Stack<Bitmap> undo = new Stack<Bitmap>();
        Stack<Bitmap> redo = new Stack<Bitmap>();
        public Form1()
        {
            InitializeComponent();
        }

        private void Snapshot()
        {
            // 1) Undo'ya mevcut resmi at
            undo.Push((Bitmap)sanalKagit.Clone());

            // 2) Yeni işlem başladıysa redo artık geçersiz -> temizle
            foreach (var b in redo) b.Dispose();
            redo.Clear();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            sanalKagit = new Bitmap(pbTuval.Width, pbTuval.Height);
            g = Graphics.FromImage(sanalKagit);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.Clear(arkaPlanRengi);
            pbTuval.Image = sanalKagit;
            kalem = new Pen(seciliRenk, kalemKalinlik);
            kalem.StartCap = LineCap.Round;
            kalem.EndCap = LineCap.Round;
            kalem.LineJoin = LineJoin.Round;
        }

        private void pbTuval_MouseMove(object sender, MouseEventArgs e)
        {
            if (!ciziyorMu) return;

            // Kalem/Silgi -> senin mevcut çizgi mantığı
            if (aktifArac == Arac.Kalem || aktifArac == Arac.Silgi)
            {
                g.DrawLine(kalem, ilkNokta, e.Location);
                ilkNokta = e.Location;
                pbTuval.Invalidate();
                return;
            }

            // Şekiller -> preview
            if (sekilCiziliyor)
            {
                sanalKagit.Dispose();
                sanalKagit = (Bitmap)onizlemeKopya.Clone();
                g.Dispose();
                g = Graphics.FromImage(sanalKagit);

                // kalite ayarlarını tekrar ver
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;

                CizSekilPreview(baslangic, e.Location);
                pbTuval.Image = sanalKagit;
                pbTuval.Invalidate();
            }
        }

        private void pbTuval_MouseDown(object sender, MouseEventArgs e)
        {
            Snapshot();

            ciziyorMu = true;
            ilkNokta = e.Location;

            if (aktifArac == Arac.Cizgi || aktifArac == Arac.Dikdortgen || aktifArac == Arac.Daire || aktifArac == Arac.Ucgen)
            {
                sekilCiziliyor = true;
                baslangic = e.Location;
                onizlemeKopya = (Bitmap)sanalKagit.Clone(); // mevcut resmi kopyala
            }
        }

        private void pbTuval_MouseUp(object sender, MouseEventArgs e)
        {
            ciziyorMu = false;

            if (sekilCiziliyor)
            {
                // zaten son preview sanalKagit üstünde, kalıcı oldu
                sekilCiziliyor = false;

                onizlemeKopya?.Dispose();
                onizlemeKopya = null;

                pbTuval.Invalidate();
            }
        }

        private void btnSiyah_Click(object sender, EventArgs e)
        {
            seciliRenk = Color.Black;
            silgiModu = false;
            kalem.Color = seciliRenk;
            kalem.Width = kalemKalinlik;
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

        private void btnSilgi_Click(object sender, EventArgs e)
        {
            silgiModu = true;
            aktifArac = Arac.Silgi;
            kalem.Color = arkaPlanRengi;
            kalem.Width = silgiKalinlik;
            toolStripComboBox1.SelectedItem = silgiKalinlik.ToString();
        }

        private void btnTumSil_Click(object sender, EventArgs e)
        {
            Snapshot();
            g.Clear(arkaPlanRengi);
            pbTuval.Invalidate();
        }

        private void btnPalet_Click(object sender, EventArgs e)
        {
            if (colorDialog1.ShowDialog() == DialogResult.OK)
            {
                seciliRenk = colorDialog1.Color;
                silgiModu = false;
                kalem.Color = seciliRenk;
                kalem.Width = kalemKalinlik;
            }
        }

        private void btnArkaPlan_Click(object sender, EventArgs e)
        {
            if (colorDialog1.ShowDialog() == DialogResult.OK)
            {
                Snapshot();

                arkaPlanRengi = colorDialog1.Color;
                g.Clear(arkaPlanRengi);
                pbTuval.Invalidate();
            }
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            SaveFileDialog kaydet = new SaveFileDialog();
            kaydet.Filter = "PNG Dosyası|*.png|JPG Dosyası|*.jpg";
            if (kaydet.ShowDialog() == DialogResult.OK)
            {
                sanalKagit.Save(kaydet.FileName);
                MessageBox.Show("Başarıyla Kaydedildi!");
            }
        }

        private void btnKalem_Click(object sender, EventArgs e)
        {
            silgiModu = false;
            aktifArac = Arac.Kalem;
            kalem.Color = seciliRenk;
            kalem.Width = kalemKalinlik;
            toolStripComboBox1.SelectedItem = kalemKalinlik.ToString();
        }

        private void CizSekilPreview(Point p1, Point p2)
        {
            Rectangle r = GetRect(p1, p2);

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
                    Point a = new Point(r.Left + r.Width / 2, r.Top);
                    Point b = new Point(r.Left, r.Bottom);
                    Point c = new Point(r.Right, r.Bottom);
                    g.DrawPolygon(kalem, new[] { a, b, c });
                    break;
            }
        }

        private Rectangle GetRect(Point p1, Point p2)
        {
            int x = Math.Min(p1.X, p2.X);
            int y = Math.Min(p1.Y, p2.Y);
            int w = Math.Abs(p1.X - p2.X);
            int h = Math.Abs(p1.Y - p2.Y);
            return new Rectangle(x, y, w, h);
        }

        private void btnUcgen_Click(object sender, EventArgs e)
        {
            aktifArac = Arac.Ucgen;
            silgiModu = false;
        }

        private void btnKare_Click(object sender, EventArgs e)
        {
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

        private void toolStripComboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            var item = toolStripComboBox1.SelectedItem;
            if (item == null) return;

            if (!float.TryParse(item.ToString(), out float secilen)) return;

            if (silgiModu)
            {
                silgiKalinlik = secilen;
                kalem.Width = silgiKalinlik;
            }
            else
            {
                kalemKalinlik = secilen;
                kalem.Width = kalemKalinlik;
            }
        }

        private void btnResimEkle_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Resimler|*.png;*.jpg;*.jpeg;*.bmp";
                if (ofd.ShowDialog() != DialogResult.OK) return;

                using (Image img = Image.FromFile(ofd.FileName))
                {
                    // resmi canvas’a sığdır
                    g.DrawImage(img, new Rectangle(0, 0, pbTuval.Width, pbTuval.Height));
                }
                pbTuval.Invalidate();
            }
        }

        private void btnGeriAl_Click(object sender, EventArgs e)
        {
            if (undo.Count == 0) return;

            // mevcut durumu redo'ya koy
            redo.Push((Bitmap)sanalKagit.Clone());

            // undo'dan bir önceki durumu yükle
            sanalKagit.Dispose();
            sanalKagit = undo.Pop();

            g.Dispose();
            g = Graphics.FromImage(sanalKagit);

            // kalite ayarlarını geri ver
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;

            pbTuval.Image = sanalKagit;
            pbTuval.Invalidate();
        }

        private void btnİleriAl_Click(object sender, EventArgs e)
        {
            if (redo.Count == 0) return;

            // mevcut durumu undo'ya koy
            undo.Push((Bitmap)sanalKagit.Clone());

            // redo'dan bir sonraki durumu yükle
            sanalKagit.Dispose();
            sanalKagit = redo.Pop();

            g.Dispose();
            g = Graphics.FromImage(sanalKagit);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;

            pbTuval.Image = sanalKagit;
            pbTuval.Invalidate();
        }
    }
}
