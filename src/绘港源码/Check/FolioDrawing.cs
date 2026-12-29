using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Frames;
using PetNest.Contracts;
using PetNest.Domain;
using PetNest.Harbor;
using PetNest.Infrastructure;

namespace Harbor.Check;

internal sealed partial class Screen
{
    // 原创离屏夹具「柚灯」：带头饰、围巾、手足和不对称尾鳍，便于辨认错位和镜像。
    internal static byte[] Finch(bool matte=false)
    {
        var v=new DrawingVisual();
        using(var d=v.RenderOpen())
        {
            Color C(string c)=>(Color)ColorConverter.ConvertFromString("#"+c);
            Brush B(string c)=>new SolidColorBrush(C(c));
            Brush G(string a,string b)=>new LinearGradientBrush(C(a),C(b),68);
            Pen P(double size=6,string color="203950")=>new(B(color),size){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
            void Shape(string path,Brush? fill,double w=6)=>d.DrawGeometry(fill,w>0?P(w):null,Geometry.Parse(path));
            void Oval(int x,int y,int rx,int ry,Brush fill,int w=0)=>d.DrawEllipse(fill,w>0?P(w):null,new Point(x,y),rx,ry);
            void Line(string path,string c="203950",double w=5)=>d.DrawGeometry(null,P(w,c),Geometry.Parse(path));
            if(matte)d.DrawRectangle(Brushes.White,null,new Rect(0,0,512,512));
            var gold=G("FFDC68","F49C41");var ice=B("E2FFF5");var teal=G("63DEBF","269C97");var paper=B("FFF9E9");
            Shape("M371 367 Q419 295 464 314 Q461 356 432 365 Q469 373 454 397 Q418 416 367 403 Z",teal);
            Line("M405 373 Q431 345 444 337","BFF4D8",6);
            Shape("M179 408 Q195 427 190 458 Q150 477 118 457 Q112 434 153 433 L156 408 Z",gold);
            Shape("M320 410 Q319 424 322 434 Q364 431 361 456 Q321 477 287 458 L284 409 Z",gold);
            Shape("M125 245 C79 352 93 432 238 442 Q392 450 388 337 Q386 276 347 226 Z",teal);
            Oval(243,356,99,78,paper);
            Shape("M130 275 C97 266 53 322 69 361 C77 380 102 374 120 356 Q146 323 136 292 Z",teal);
            Line("M84 342 Q77 319 108 302","AFF5D8",7);
            Shape("M352 274 Q406 290 397 359 Q383 392 348 352 Q324 331 335 294 Z",teal);
            Shape("M286 268 Q331 324 353 367 L318 359 L298 386 Q290 341 261 305 Z",G("F87A50","CB463E"));
            Line("M300 350 L335 335","FECD72",8);
            Shape("M134 254 Q235 283 346 244 Q365 253 357 286 C326 320 191 339 120 288 Q110 270 134 254 Z",G("FF9851","EA563D"));
            Line("M133 276 Q228 321 343 269","FFC577",7);
            Oval(272,315,20,20,gold,5);
            Shape("M272 302 L276 311 L285 315 L276 319 L272 328 L268 319 L259 315 L268 311 Z",paper,0);
            Shape("M201 90 Q180 56 206 52 Q230 50 239 76 C233 21 291 22 262 78 C303 43 328 77 286 95 C395 110 437 248 350 275 C275 298 154 301 100 261 C53 223 89 114 201 90 Z",teal);
            Shape("M235 143 C138 87 69 225 125 255 Q162 285 245 279 Q378 279 377 218 C370 147 288 102 250 155 Z",paper,0);
            Line("M145 122 Q171 108 191 108","B0F6D3",7);
            Line("M106 167 L114 153","B0F6D3",6);
            Oval(134,222,22,11,B("F8AF8B"));Oval(343,222,22,11,B("F8AF8B"));
            foreach(int x in new[]{172,303})
            {
                Oval(x,196,18,25,B("18344D"));Oval(x+2,203,12,12,B("347079"));
                Oval(x-5,186,6,7,Brushes.White);Oval(x+7,202,3,3,ice);
            }
            Shape("M210 218 Q237 199 266 218 Q243 254 210 218 Z",gold,4.5);
            Line("M216 219 Q237 226 258 219","CE692C",2.8);
            Shape("M273 111 C278 54 352 43 385 88 L363 132 Q310 104 273 111 Z",G("3C6583","203950"));
            Line("M289 89 Q329 79 370 108","FFC05E",10);
            Shape("M263 105 Q327 90 378 124 Q369 153 340 144 Q309 129 267 126 Q246 117 263 105 Z",G("416486","263E56"),5);
            Oval(330,84,16,16,gold,4);
            Line("M330 76 L330 92 M322 85 L338 85","FFF4C2",4);
            Line("M213 381 Q245 397 268 380","E5C487",5);
            Line("M226 401 L244 406","E5C487",5);
        }
        var bitmap=new RenderTargetBitmap(512,512,96,96,PixelFormats.Pbgra32);
        bitmap.Render(v);
        using var ms=new MemoryStream();
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));png.Save(ms);
        return ms.ToArray();
    }

    internal const string SampleRig="""
{"version":1,"head":[0.438,0.341,0.365,0.253],"eyes":[[0.273,0.374,0.049,0.06],[0.599,0.374,0.049,0.06]],"mouth":[0.437,0.431,0.072,0.042],"hands":[[0.089,0.731,0.098,0.122],[0.765,0.706,0.087,0.13]],"feet":[[0.235,0.951,0.1,0.063],[0.64,0.951,0.098,0.063]],"tail":[0.904,0.75,0.1,0.13],"nature":"hop","accent":"#246C73","motions":{"work":{"swing":0.92,"hands":1.22,"lift":0.85,"delay":0.08,"keys":[[-0.4,0,0,0],[0,0,0.4,0.9],[0.4,0,0.2,0],[0,0.3,-0.5,-0.1]]},"rest":{"lift":1.15},"talk":{"swing":0.88},"move":{"lift":0.98},"eat":{"speed":0.82},"play":{"delay":0.08,"speed":1.1}}}
""";
    internal void FolioFrameCheck()
    {
        string At(string path)=>Path.Combine(folder,path);
        File.WriteAllBytes(At("柚灯.png"),Finch());
        File.WriteAllBytes(At("浅底.png"),Finch(true));
        File.WriteAllText(At("rig.json"),SampleRig);
        var portrait=Portrait.Load(At("柚灯.png"));
        Task.Run(()=>VisualEndpoint(portrait)).GetAwaiter().GetResult();
        var plan=Direction.Ensure(SampleRig,"all");
        Require(Portrait.Load(At("浅底.png")).Removed && !portrait.Removed,"matte detection");
        VerifyBoxes();VerifyFace(portrait,plan);VerifyActing(portrait,plan);
        var kit=At("外部工具");
        Kit.Write(kit,true);
        Require(File.Exists(At("外部工具/Engine/Score.cs")),"kit");
        var test=PetNest.Frames.Press.Render(portrait,plan,PetNest.Frames.Press.Work,At("试做"));
        Require(test.Results.Length==1 && test.Total==80 && !Directory.Exists(At("试做/animations/a057")),"sample scope");
        bool refused=false;
        try{HarborPanel.CheckAnimation(test.Folder);}catch(InvalidDataException){refused=true;}
        Require(refused,"sample accepted as complete");
        using var stop=new CancellationTokenSource();
        stop.Cancel();
        try{PetNest.Frames.Press.Render(portrait,plan,"all",At("已取消"),ct:stop.Token);throw new Exception("cancel ignored");}
        catch(OperationCanceledException){}
        Require(!Directory.Exists(At("已取消")),"partial directory");
        var full=PetNest.Frames.Press.Render(portrait,plan,"all",At("成品"));
        var pack=HarborPanel.CheckAnimation(full.Folder);
        Require(full.Results.Length==106 && pack.Menu.Count==106 && Repertoire.Main.Length==18,"wrong counts");
        var anim=avatar.Animator;anim.Replace(pack);
        string Resolve()=> (string)anim.GetType().GetMethod("Resolve",Private)!.Invoke(anim,null)!;
        foreach(var clip in Repertoire.Main)
        {
            Require(pack.Binding(clip.Cue)==clip.Id,clip.Key+" binding");
            anim.SetCue(clip.Cue);
            Require(Resolve()==clip.Id,clip.Key+" resolver chose "+Resolve());
        }
        foreach(var clip in Repertoire.All)
        {
            var frames=pack.Read(clip.Id);
            Require(frames!=null && frames.Frames.Length==clip.Length && anim.Preview(clip.Id) && Resolve()==clip.Id,clip.Key);
            anim.Preview(null);
        }
        VerifyActivityChain(pack);
        var dir=At("试做/animations/a053");
        foreach(string sample in Directory.GetFiles(dir))
            Require(File.ReadAllBytes(sample).SequenceEqual(File.ReadAllBytes(At("成品/animations/a053/"+Path.GetFileName(sample)))),"identity drift");
        OtherShapes();
        Console.WriteLine("PASS FramePress: a053 only, 80 deterministic frames; "+full.Summary+"; 18/18 bindings via Animator.Resolve, 106/106 menu clips; work a053 -> a103/a054/a100/a055 -> a053; speech a086, kit, cancellation, sample not installed");
    }

    void VerifyActivityChain(LocalPack pack)
    {
        var anim=avatar.Animator;
        string Resolve()=> (string)anim.GetType().GetMethod("Resolve",Private)!.Invoke(anim,null)!;
        anim.Still=false;anim.Saver=false;
        anim.GetType().GetProperty("Varied",Private)!.SetValue(anim,true);
        try
        {
            anim.SetVisible(true);
            TestJobFlow();
        }
        finally
        {
            anim.SetSpeaking(false);
            anim.SetVisible(false);
        }

        void TestJobFlow()
        {
            anim.SetCue("idle");
            Require(Resolve()=="a057","idle before job");
            var tasks=pet.Book.Jobs.Values.Concat(pet.Book.Courses.Values).Append(pet.Book.Rest).ToArray();
            foreach(var task in tasks)Require(pack.Binding(task.Cue)!=null,"missing "+task.Label+" cue="+task.Cue);
            pet.Start(pet.Book.Jobs["proofdesk"]);
            Require(Resolve()=="a053","work did not start "+Resolve());
            pet.Pause();
            Require(Resolve()=="a057","pause "+Resolve());
            pet.Resume();
            Require(Resolve()=="a053","resume "+Resolve());
            var variation=anim.GetType().GetMethod("TryVariation",Private)!;
            bool Next()=>(bool)variation.Invoke(anim,null)!;
            foreach(var cue in new[]{"a103","a054","a100","a055"})
            {
                Require(Resolve()=="a053" && Next() && Resolve()==cue && !Next(),"work flow "+cue+" got "+Resolve());
                anim.Preview(null);
            }
            void Stop()
            {
                pet.Pause();pet.Stop(pet.Current!.Key);
                Require(pet.Current==null && Resolve()=="a057","clear "+Resolve());
            }
            Stop();
            foreach(var (job,clip) in new[]{("dataprep","a012"),("swatch","a103"),("stagehand","a050")})
            {
                pet.Start(pet.Book.Jobs[job]);
                Require(Resolve()==clip,"job "+job+" expected "+clip+", got "+Resolve());Stop();
            }
            pet.Start(pet.Book.Courses["garden.1"]);
            Require(Resolve()=="a054","study "+Resolve());Stop();
            pet.Start(pet.Book.Rest);
            Require(Resolve()=="a017","rest "+Resolve());Stop();
            pet.Play("palette");
            Require(Resolve()=="a016","game "+Resolve());Stop();
            pet.Depart(pet.Prepare(new Pack("near","pier",[],null,0,null)));
            Require(Resolve()=="a018","trip "+Resolve());
            pet.SkipPreview(TimeSpan.FromMinutes(pet.Current!.Plan.Minutes+1));
            Require(pet.Trip==null && Resolve()=="a057","arrival "+Resolve());
            Console.WriteLine($"PASS on activity: {tasks.Length} plans have bindings; job/stop/pause/resume, code/log/music/study/rest/game/travel/return");
            anim.SetSpeaking(true);
            Require(Resolve()=="a086" && !Next(),"talk");
        }
    }
}
