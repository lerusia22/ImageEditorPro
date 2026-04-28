using Microsoft.Win32;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace WpfApp4
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        BitmapImage originalImage;
        WriteableBitmap processedImage;
        BitmapSource _originalBitmap;
        public MainWindow()

        {
            InitializeComponent();
        }
        public void LoadPhoto(object sender, RoutedEventArgs e)
        {
            var open = new Microsoft.Win32.OpenFileDialog();
            open.Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.webp";

            if (open.ShowDialog() == true)
            {
                originalImage = new BitmapImage(new Uri(open.FileName));
                Preview.Source = originalImage;
            }

        }
        private void ApplyChanges_Click(object sender, RoutedEventArgs e)
        {
            if (originalImage == null)
                return;

           
            double scale = SizeSlider.Value;
            BitmapSource scaled = ScaleImage(originalImage, scale);

            
            processedImage = new WriteableBitmap(scaled);


            Preview.Source = processedImage;
        }


    
    private void SaveImage_Click(object sender, RoutedEventArgs e)
        {
            if (processedImage == null)
                return;

            var dialog = new SaveFileDialog();
            dialog.Filter = "PNG Image|*.png";

            if (dialog.ShowDialog() == true)
            {
                using (var file = File.OpenWrite(dialog.FileName))
                {
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(processedImage));
                    encoder.Save(file);
                }
            }
        }

        private BitmapSource ScaleImage(BitmapSource source, double scale)
        {
            var transform = new ScaleTransform(scale, scale);
            return new TransformedBitmap(source, transform);
        }

        private void ApplyContrastAndSaturation(WriteableBitmap bmp, double contrast, double saturation)
        {
            int width = bmp.PixelWidth;
            int height = bmp.PixelHeight;
            int stride = width * 4;

            byte[] pixels = new byte[height * stride];

            bmp.CopyPixels(pixels, stride, 0);

            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte b = pixels[i + 0];
                byte g = pixels[i + 1];
                byte r = pixels[i + 2];

                r = AdjustContrast(r, contrast);
                g = AdjustContrast(g, contrast);
                b = AdjustContrast(b, contrast);

             
                double gray = 0.3 * r + 0.59 * g + 0.11 * b;

                r = (byte)Math.Clamp(gray + (r - gray) * saturation, 0, 255);
                g = (byte)Math.Clamp(gray + (g - gray) * saturation, 0, 255);
                b = (byte)Math.Clamp(gray + (b - gray) * saturation, 0, 255);

                pixels[i + 0] = b;
                pixels[i + 1] = g;
                pixels[i + 2] = r;
            }

            
            bmp.WritePixels(new Int32Rect(0, 0, width, height), pixels, stride, 0);
        }

        private byte AdjustContrast(byte color, double contrast)
        {
            double newColor = (color - 128) * contrast + 128;
            return (byte)Math.Clamp(newColor, 0, 255);
        }
        private void sharpenessSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (originalImage != null) ApplyFilter();
        }

        private void ApplyFilter()
        {
            int strength = (int)sharpenessSlider.Value;
            Preview.Source = SharpenImage(originalImage, strength);
        }

        private BitmapSource SharpenImage(BitmapSource source, int strength)
        {
            FormatConvertedBitmap fcb = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
            int width = fcb.PixelWidth;
            int height = fcb.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            fcb.CopyPixels(pixels, stride, 0);

            byte[] newPixels = new byte[pixels.Length];
            Array.Copy(pixels, newPixels, pixels.Length);

            int[,] kernel = {
                { -1, -1, -1 },
                { -1,  (8 + strength), -1 },
                { -1, -1, -1 }
            };

            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        double sum = 0;
                        for (int ky = -1; ky <= 1; ky++)
                        {
                            for (int kx = -1; kx <= 1; kx++)
                            {
                                int pixelIdx = ((y + ky) * stride) + ((x + kx) * 4) + c;
                                sum += pixels[pixelIdx] * kernel[ky + 1, kx + 1];
                            }
                        }
                        int currentIdx = (y * stride) + (x * 4) + c;
                        newPixels[currentIdx] = (byte)Math.Min(Math.Max(sum, 0), 255);
                    }
                    newPixels[(y * stride) + (x * 4) + 3] = pixels[(y * stride) + (x * 4) + 3];
                }
            }

            return BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, newPixels, stride);
        }
    }
}
