using System;
using System.IO;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
class Smoke
{
    static void Assert(bool value, string message) { if (!value) throw new Exception(message); }
    [STAThread] static int Main(string[] args)
    {
        try
        {
            VideoEngine.Tools = Path.GetFullPath(args[0]);
            string dir = Path.GetFullPath(args[1]); string input = Path.Combine(dir,"來源 測試.mp4");
            string original = Convert.ToBase64String(System.Security.Cryptography.SHA256.Create().ComputeHash(File.ReadAllBytes(input)));
            foreach(bool h264 in new bool[] {false,true})
            {
                string output = Path.Combine(dir,h264 ? "h264.mp4" : "h265.mp4"); int progress = 0;
                new VideoEngine().Compress(input,output,0,h264,false,delegate(int p){ progress=p; });
                Assert(progress==100,"Progress not complete");
                Assert(Math.Abs(VideoEngine.Duration(VideoEngine.Probe(output))-VideoEngine.Duration(VideoEngine.Probe(input)))<0.15,"Duration changed");
                var streams=(System.Collections.IEnumerable)VideoEngine.Probe(output)["streams"]; int videos=0,audios=0; foreach(var item in streams) {var s=(System.Collections.Generic.Dictionary<string,object>)item; if(Convert.ToString(s["codec_type"])=="video") {videos++; Assert(Convert.ToInt32(s["width"])==320 && Convert.ToInt32(s["height"])==180,"Resolution changed");} if(Convert.ToString(s["codec_type"])=="audio") audios++;} Assert(videos==1 && audios==1,"Missing media tracks"); bool refused=false; try { new VideoEngine().Compress(input,output,0,h264,false,delegate(int p){}); } catch { refused=true; }
                Assert(refused,"Existing output overwritten");
            }
            string preview=Path.Combine(dir,"preview.mp4"); new VideoEngine().Compress(input,preview,0,false,true,delegate(int p){});
            Assert(Math.Abs(VideoEngine.Duration(VideoEngine.Probe(preview))-10)<0.15,"Preview must be 10 seconds");
            Assert(VideoEngine.ReadResolution(input) == new Size(320, 180), "Source resolution incorrect");
            Assert(VideoEngine.ScaledSize(new Size(1920, 1080), 75) == new Size(1440, 810), "Scaled resolution incorrect");
            int estimateProgress = 0;
            string unicodeDirectory = Directory.CreateDirectory(Path.Combine(dir, "中")).FullName;
            string unicodeInput = Path.Combine(unicodeDirectory, Path.GetFileName(input));
            File.Copy(input, unicodeInput);
            long estimate;
            var consoleEncoding = Console.OutputEncoding;
            try
            {
                Console.OutputEncoding = System.Text.Encoding.GetEncoding(950);
                Assert(VideoEngine.ReadResolution(unicodeInput) == new Size(320, 180), "Source resolution incorrect under Big5");
                estimate = new VideoEngine().Estimate(unicodeInput, 0, true, true, "cpu", 50, n => estimateProgress = n);
            }
            finally { Console.OutputEncoding = consoleEncoding; }
            Assert(estimate > 0 && estimateProgress == 100, "Estimate did not complete");
            int comparisonProgress = 0;
            long[] compared = new VideoEngine().EstimateSizes(input, 0, true, true, "cpu", new[] { 100, 90, 80 }, n =>
            {
                Assert(n >= comparisonProgress && n <= 100, "Comparison progress is invalid");
                comparisonProgress = n;
            });
            Assert(compared.Length == 3 && comparisonProgress == 100, "Comparison did not complete");
            foreach (long predicted in compared) Assert(predicted > 0, "Comparison returned an empty estimate");
            foreach (bool sample in new[] { false, true })
            {
                string scaled = Path.Combine(dir, sample ? "scaled-preview.mp4" : "scaled.mp4");
                long limit = sample ? 1 : new FileInfo(input).Length;
                long encodedBytes = new VideoEngine().Compress(input, scaled, 0, true, sample, true, "cpu", 50, limit, n => {});
                Assert(VideoEngine.ReadResolution(scaled) == new Size(160, 90), "Output did not use the selected resolution");
                Assert(encodedBytes == new FileInfo(scaled).Length, "Published output size incorrect");
                if (!sample)
                {
                    long actual = new FileInfo(scaled).Length;
                    Assert(estimate > actual / 2 && estimate < actual * 2, "Estimate outside expected range for the test video");
                }
            }
            string discarded = Path.Combine(dir, "not-smaller.mp4");
            long discardedBytes = new VideoEngine().Compress(input, discarded, 0, true, false, true, "cpu", 50, 1, n => {});
            Assert(discardedBytes > 1 && !File.Exists(discarded), "Size protection published a larger file");
            var estimateEngine = new VideoEngine();
            bool estimateCancelled = false;
            try { estimateEngine.Estimate(input, 0, true, true, "cpu", 50, n => estimateEngine.Cancelled = true); }
            catch (OperationCanceledException) { estimateCancelled = true; }
            Assert(estimateCancelled, "Estimate cancellation failed");
            Console.WriteLine("PASS: Resolution, preview, estimate, comparison, cancellation, and size protection.");
            foreach(bool h264 in new bool[] { false, true }) foreach(string hw in new string[] { "cpu", "nvenc", "qsv", "amf" }) {
                if(hw != "cpu" && !VideoEngine.HardwareAvailable(h264, hw)) { Console.WriteLine("Unavailable: " + hw + " h264=" + h264); continue; }
                foreach(bool speed in new bool[] { false, true }) {
                    string result=Path.Combine(dir, "mode-"+h264+"-"+hw+"-"+speed+".mp4");
                    new VideoEngine().Compress(input,result,0,h264,true,speed,hw,delegate(int n){});
                    Assert(Math.Abs(VideoEngine.Duration(VideoEngine.Probe(result))-10)<0.15,"Mode output duration incorrect");
                    Console.WriteLine("PASS mode: " + hw + " h264="+h264+" speed="+speed);
                }
            }
            bool sameRefused=false; try { new VideoEngine().Compress(input,input,0,false,false,delegate(int p){}); } catch { sameRefused=true; }
            Assert(sameRefused,"Source overwritten");
            string cancelled=Path.Combine(dir,"cancelled.mp4"); var engine=new VideoEngine(); bool cancellation=false;
            try { engine.Compress(input,cancelled,0,false,false,delegate(int p){engine.Cancelled=true;}); } catch(OperationCanceledException) {cancellation=true;}
            Assert(cancellation && !File.Exists(cancelled),"Cancellation failed");
            Assert(Directory.GetFiles(dir,".video-compressor-*.mp4").Length==0,"Temporary file leaked");
            bool hdrRefused=false; try {new VideoEngine().Compress(Path.Combine(dir,"hdr.mp4"),Path.Combine(dir,"hdr-output.mp4"),0,false,false,delegate(int p){});}catch(Exception e){hdrRefused=e.Message.Contains("HDR");} Assert(hdrRefused,"HDR protection failed"); string bad=Path.Combine(dir,"broken.mp4"); File.WriteAllText(bad,"not video"); bool badRefused=false;
            try {new VideoEngine().Compress(bad,Path.Combine(dir,"bad-output.mp4"),0,false,false,delegate(int p){});}catch{badRefused=true;}
            Assert(badRefused,"Broken input accepted");
            Assert(original==Convert.ToBase64String(System.Security.Cryptography.SHA256.Create().ComputeHash(File.ReadAllBytes(input))),"Source changed");
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            using(var form=new VideoCompressor()) { form.StartPosition=FormStartPosition.Manual; form.Location=new Point(-32000,-32000); form.Show(); Application.DoEvents(); using(var bmp=new Bitmap(form.Width,form.Height)) {form.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height)); bmp.Save(Path.Combine(dir,"ui.png"));} }
            Console.WriteLine("PASS: H.264/H.265, Unicode paths, duration, preview, overwrite protection, cancellation, cleanup, invalid input, original hash, form render.");
            return 0;
        } catch(Exception e) {Console.Error.WriteLine(e);return 1;}
    }
}
