namespace PetNest.Harbor;

internal sealed partial class Drawing
{
    // 同一套 48 像素图形用于货架、工坊、背包和房间预览。
    void PierArt(string type)
    {
        const string ink=Navy,amber="#FFC35F",apple="#EA6858",peach="#FCA080",plum="#8865AC",blue="#67AEDF",
            sea="#36B2A4",mint="#88C678",sky="#94DBEF",sand="#FFE2A6",tan="#BF8056",clay="#B85045",milk="#FFFEF4";
        void Back(string c) => Box(0,0,48,48,c,11);
        void Bowl(string liquid,string shell)
        {
            Path("M6,20 Q9,38 22,39 H26 Q39,38 42,20Z",shell,ink,2);
            Line(17,39,31,39,ink,2.8);
            Oval(24,20,18,7,liquid,ink,2);
            Path("M14,29 Q24,34 34,29",null,Cream,2);
        }
        void Drink(string body,string lid)
        {
            Path("M12,14 H36 L33,39 H15 Z",body,ink,2);
            Box(10,11,28,6,lid,2,ink,2);
            Dot(24,27,6,Cream,ink);
        }
        void Parcel(string c,string lid)
        {
            Box(8,17,32,21,c,4,ink,2);
            Box(6,12,36,10,lid,3,ink,2);
            Box(11,25,8,5,amber,1,ink);
        }
        void Tick(double x,double y,string c) => Path(FormattableString.Invariant($"M{x}, {y-5} l2,3 4,2 -4,2 -2,4 -2,-4 -4,-2 4,-2Z"),c,ink,1);
        void Radio()
        {
            Box(9,11,30,28,apple,4,ink,2);
            Dot(24,24,11,ink,Cream,1);Dot(24,24,6,ink,plum);Dot(24,24,3,amber);
            Line(36,14,33,27,Cream,2.4);Dot(35,15,2,amber);
        }

        if(type is "cracker" or "eggroll" or "corn" or "soymilk" or "lime" or "peach" or "sandwich" or "porridge" or "plum" or "miso" or "cocoa" or "noodle" or "chowder" or "salmon" or "pilaf" or "picnic")
            Back("#FFEBD9");
        switch(type)
        {
            case "cracker":
                Box(9,11,29,27,amber,5,ink,2);
                Box(9,8,29,26,sand,5,ink,2);
                for(int j=0;j<3;j++) for(int i=0;i<3;i++) Dot(16+i*8,14+j*7,1.35,tan);
                break;
            case "eggroll":
                Path("M6,23 L25,9 Q29,7 32,10 L41,20 21,36Z",amber,ink,2);
                Oval(15,29,10,9,sand,ink,2);
                Path("M15,28 Q19,34 20,28 Q17,20 10,27 Q6,34 20,36",null,tan,2);
                Path("M14,17 L21,12 36,26 29,31Z","#345653",ink,1.3);
                break;
            case "corn":
                Path("M10,33 Q19,6 32,7 Q46,9 30,29 L18,39Z",amber,ink,2);
                Path("M16,20 L27,29 M20,15 L33,24 M25,11 L36,18 M34,10 L17,32 M38,13 L21,34",null,"#E89545",1.5);
                Path("M7,41 Q5,28 13,17 L16,30 Q28,32 38,23 Q32,42 7,41Z",mint,ink,2);
                break;
            case "soymilk":
                Path("M21,16 L27,6 H33",null,sea,3);
                Drink(milk,amber); Path("M21,25 Q20,21 25,24 Q32,30 25,30 Q20,32 21,25Z",amber,tan);
                break;
            case "lime":
                Path("M23,16 L28,6 H36",null,ink,2.5);
                Drink(sky,mint); Dot(16,15,8,mint,ink,1.8);Dot(16,15,5,sand);
                Line(11,15,21,15,milk);Line(16,10,16,20,milk);
                Dot(23,27,2,sea);Dot(28,32,1.8,milk);
                break;
            case "peach":
                Oval(24,34,19,6,sky,ink,2);
                Path("M10,32 L15,14 Q25,8 33,14 L38,32 Q24,38 10,32Z",milk,ink,2);
                Path("M13,21 L15,14 Q23,8 33,14 L35,21 Q31,27 26,21 Q21,15 19,23 Q16,26 13,21Z",apple,ink);
                Dot(23,10,4,clay,ink);Dot(28,13,3,plum,ink);
                break;
            case "sandwich":
                Path("M6,29 L31,9 41,30V38H6Z",amber,ink,2);
                Path("M6,27 L30,8 42,27V32L35,31 30,34 22,30 15,33 6,31Z",mint,ink);
                Path("M6,25 L29,7 42,26 H6Z",sand,ink,2);
                Line(12,29,37,29,apple,2);Dot(24,20,2,tan);Dot(30,17,1.6,tan);
                break;
            case "porridge":
                Bowl(amber,clay);Dot(16,19,2.6,milk);Dot(28,22,2.5,mint);Dot(22,20,2,milk);
                Path("M18,12Q15,9 18,6 M27,11Q24,8 27,5",null,tan,2);
                break;
            case "plum":
                Drink(apple,plum);Dot(23,27,4,clay);Path("M23,23 Q29,15 30,23Z",mint,ink,1.2);
                Line(16,10,19,5,tan,3);
                break;
            case "miso":
                Bowl(tan,sea);Box(12,16,8,6,milk,1);Box(25,19,8,6,sand,1);
                Line(29,17,39,7,tan,3);Dot(22,17,2,mint);
                break;
            case "cocoa":
                Dot(35,25,8,milk,ink,2);Dot(35,25,4,peach,ink);
                Box(7,13,28,25,apple,7,ink,2);Oval(21,15,14,5,Brown,ink,2);
                Box(17,9,8,7,milk,2,tan,1);Tick(21,28,amber);
                break;
            case "noodle":
                Bowl(amber,apple);
                Path("M12,20 Q17,11 22,20 T35,18 M17,22 Q21,18 27,23",null,milk,2.3);
                Oval(29,17,7,5,Cream,tan);Dot(29,17,3,amber);Line(13,11,38,6,Brown,2);Line(13,14,39,10,tan,2);
                break;
            case "chowder":
                Bowl(sand,blue);Box(16,16,5,5,amber,1,tan,1);Box(24,20,6,5,amber,1,tan,1);
                Path("M19,18 Q17,10 8,14 Q10,20 19,18 M26,18 Q32,11 36,17Z",mint,ink,1.2);
                break;
            case "salmon":
                Oval(24,25,20,14,milk,ink,2);Oval(24,25,16,10,sand,sky);
                Path("M9,28 Q17,12 33,17 Q43,26 23,31 Q14,33 9,28Z",peach,ink,1.8);
                Path("M16,22L20,29 M22,18L26,27 M28,18L32,24",null,Cream,2);Dot(34,30,4,mint,ink);
                break;
            case "pilaf":
                Bowl(milk,plum);
                for(int i=0;i<3;i++) Oval(15+i*9,17+i%2*4,3,4,tan,Brown);
                Line(15,22,22,24,mint,2);Line(23,16,24,13,amber);
                break;
            case "picnic":
                Path("M13,22 Q18,-4 30,10 L36,22",null,ink,3);
                Box(9,19,30,20,tan,5,ink,2);Box(7,15,34,9,apple,3,ink,2);
                Line(10,30,38,30,sand,2);for(int i=0;i<3;i++) {Box(11+i*11,16,5,7,Cream);Line(15+i*9,25,15+i*9,37,amber);}
                break;
            case "spin":
                Back("#EFE6FA");Line(24,7,24,21,ink,4);
                Path("M7,18 H41 L24,40Z",apple,ink,2);Oval(24,18,17,6,amber,ink,2);Dot(24,17,4,sea,ink);
                Path("M8,29 Q10,36 17,37 M32,35 Q39,35 41,28",null,blue,2);break;
            case "ring":
                Back("#EFE6FA");Oval(24,36,17,5,sea,ink,2);Box(21,8,6,27,amber,3,ink,2);
                Oval(22,25,14,5,"#00FFFFFF",apple,3);Oval(27,15,12,4,"#00FFFFFF",plum,3);break;
            case "drum":
                Back("#EFE6FA");Box(9,19,30,18,apple,4,ink,2);
                Path("M10,23 L16,34 24,21 32,34 38,22",null,amber,2);
                Oval(24,19,15,6,Cream,ink,2);Line(7,6,22,17,Brown,2);Dot(22,17,3,amber,ink);Line(41,6,30,17,Brown,2);Dot(30,17,3,amber,ink);
                break;
            case "maze":
                Back("#EFE6FA");Box(7,7,34,34,sand,5,ink,2);
                Path("M14,34 V14 H34 V34 H22 V22 H28 V28",null,tan,3);
                Dot(14,33,4,blue,ink);Dot(13,32,1.3,milk);break;
            case "hoop":
                Back("#EFE6FA");Box(8,8,32,18,milk,3,ink,2);Box(17,12,14,11,peach,1,apple);
                Path("M12,24 L18,38 H30 L36,24 M16,29L28,38 M32,29L20,38",null,blue,2);
                Oval(24,23,14,4,"#00FFFFFF",clay,2.8);Dot(23,27,7,amber,ink,2);Line(18,24,28,30,Brown);break;
            case "blocks":
                Back("#EFE6FA");Box(7,24,17,15,apple,2,ink,2);Box(24,24,16,15,amber,2,ink,2);
                Path("M10,22 L22,7 36,22Z",sea,ink,2);Dot(15,31,3,milk);Box(29,29,5,5,Cream);break;
            case "chess":
                Back("#EFE6FA");Box(7,7,34,34,blue,3,ink,2);
                for(int i=0;i<4;i++) for(int j=0;j<4;j++) if((i+j)%2==0) Box(8+i*8,8+j*8,8,8,Cream,1);
                Dot(16,31,6,apple,ink,2);Dot(31,16,6,amber,ink,2);break;
            case "whistle":
                Back("#EFE6FA");Path("M8,24 Q10,8 30,16 L40,10 41,18 36,23 Q36,39 18,36 Q5,35 8,24Z",sky,ink,2);
                for(int i=0;i<3;i++) Dot(14+i*7,23+i%2*5,2.3,ink);Path("M11,11 L7,6 M16,10 L16,6",null,plum,2);break;
            case "train":
                Back("#EFE6FA");Box(6,13,16,19,apple,3,ink,2);Box(10,17,8,7,sky,1,ink);
                Box(21,21,19,11,sea,3,ink,2);Box(29,14,7,7,amber,1,ink);
                Dot(15,34,6,ink,blue);Dot(33,34,5,ink,blue);Dot(15,34,2,amber);Dot(33,34,2,amber);break;
            case "hammock":
                Back("#EFE6FA");Line(6,9,12,39,tan,4);Line(42,9,36,39,tan,4);
                Path("M7,12 Q24,28 41,12 Q24,54 7,12Z",mint,ink,2);
                Path("M11,19 Q24,32 37,19",null,amber,3);break;
            case "pinwheel":
                Back("#FCE8E4");Line(24,20,24,41,tan,3);
                Path("M24,22L8,15 24,5Z M24,22L40,29 24,38Z",apple,ink);
                Path("M24,22L30,6 40,22Z M24,22L17,38 8,22Z",sea,ink);Dot(24,22,4,amber,ink);break;
            case "stamp":
                Back("#FCE8E4");Box(10,6,28,36,milk,2,ink,1.8);Box(14,10,20,28,sky,1,blue);
                Dot(20,18,4,amber);Path("M15,33L24,21 33,33Z",sea,ink);
                for(int i=0;i<6;i++) {Dot(10,9+i*6,1.9,"#FCE8E4",ink,0.7);Dot(38,9+i*6,1.9,"#FCE8E4",ink,0.7);}break;
            case "bookmark":
                Back("#FCE8E4");Path("M12,9 H29 V40 L20,33 12,40Z",sea,ink,2);
                Path("M21,15Q31,-4 36,17 V26",null,clay,2);Dot(21,15,2,sand);Tick(20,25,milk);
                Path("M36,21 L40,33 32,33Z",apple,ink);break;
            case "soap":
                Back("#FCE8E4");Oval(24,33,18,6,amber,ink,2);
                Box(9,17,30,16,peach,6,ink,2);Box(15,21,17,6,milk,3);Dot(28,13,5,milk,blue);Dot(18,9,3,milk,blue);break;
            case "pouch":
                Back("#FCE8E4");Path("M19,17 L14,8 Q24,11 34,8 L29,17 C44,26 39,40 24,40 C9,40 4,26 19,17Z",mint,ink,2);
                Line(16,16,31,16,apple,3);Tick(24,28,Cream);break;
            case "shellbox":
                Back("#FCE8E4");Box(9,10,30,17,clay,4,ink,2);Box(13,14,22,9,sand,2);
                Box(7,25,34,13,tan,3,ink,2);Box(21,27,6,5,amber,1,ink);
                Dot(22,22,3.4,plum);Path("M25,21V8L31,11",null,ink,2);break;
            case "knit":
                Back("#FCE8E4");Box(12,7,12,32,apple,2,ink,2);Box(25,10,11,26,peach,2,ink,2);
                Box(8,11,32,16,apple,6,ink,2);
                for(int i=0;i<4;i++){Line(12+i*7,21,16+i*7,15,sand,2.5);Line(13+i*3,38,13+i*3,42,clay,2);}break;
            case "snow":
                Back("#FCE8E4");Dot(24,20,16,sky,ink,2);Box(10,33,28,7,tan,2,ink,2);
                Path("M14,28L24,11 34,28Z",sea,ink);Dot(24,12,2.5,amber);
                for(int i=0;i<5;i++) Dot(13+i*5,15+i%2*9,1.5,milk);break;
            case "starclock":
                Dot(24,24,17,tan,ink,2);Dot(24,24,13,milk,ink);
                Path("M13,27 Q20,21 24,27 T35,27 Q24,44 13,27Z",blue,sea);
                Path("M24,14 V24L30,20",null,ink,2.4);Dot(24,24,2,apple);break;
            case "prints":
                Box(7,9,34,30,tan,2,ink,2);Box(11,13,26,22,"#346596");
                Path("M22,34Q18,22 29,15 M22,29Q18,22 15,23 Q15,29 22,29 M22,26 Q28,21 32,23Q30,27 22,26",milk,Cream,1.5);break;
            case "pennants":
                Path("M6,12 Q24,23 42,12",null,ink,2);
                Path("M7,13L18,17 10,30Z",apple,ink);Path("M18,17 H30L24,35Z",sea,ink);Path("M30,17L41,13 38,30Z",blue,ink);break;
            case "skymap":
                Box(7,7,34,34,ink,4,tan,2);Dot(24,24,13,"#3C6691",sand);
                Path("M14,19 L20,23 30,15 32,27 20,31",null,sky,1.5);Tick(19,23,amber);Dot(31,16,2,milk);Dot(28,30,1.8,milk);break;
            case "globe":
                Line(23,24,23,39,ink,4);Box(13,37,21,4,tan,1,ink);
                Path("M15,7 Q-1,30 22,34 Q34,39 41,27",null,tan,3);
                Dot(25,19,13,blue,ink,2);Path("M16,12L25,9 29,14 22,17 24,22 17,19Z M26,22 L33,18 35,25 29,29Z",mint);break;
            case "greenbox":
                Path("M7,20 L24,8 41,20 V37H7Z",sky,ink,2);
                Path("M10,32 Q14,19 22,31 Q30,14 38,32Z",mint,ink);
                Line(24,9,24,36,ink);Line(7,20,41,20,Cream);Box(6,33,36,6,tan,1,ink);break;
            case "jukebox": Radio();break;
            case "wheat":
                Back("#DFF2E5");Path("M14,15 L11,7 H37L34,15 Q44,29 37,40 H11Q4,30 14,15Z",milk,ink,2);
                Line(14,15,34,15,tan,3);Path("M24,37 V20 M24,32 L17,27 M24,28 L31,22",null,"#CE9438",3);break;
            case "milk":
                Back("#DFF2E5");Box(12,15,24,25,milk,2,ink,2);
                Path("M12,15L19,6 H30L36,15Z",blue,ink,2);Box(19,7,11,4,milk,1);Box(14,33,20,6,sky);
                Path("M24,18 Q35,31 24,31Q13,31 24,18Z",blue,ink,1);break;
            case "beans":
                Back("#DFF2E5");Path("M8,28 Q18,22 35,8 Q45,23 28,34 Q11,42 8,28Z",mint,ink,2);
                for(int i=0;i<3;i++) Dot(16+i*8,30-i*6,5,sand,Brown);break;
            case "egg":
                Back("#DFF2E5");Path("M24,7 C34,7 46,40 24,40 C2,40 14,7 24,7Z",milk,ink,2);
                Dot(25,27,8,amber,tan);Dot(22,25,2,milk);break;
            case "berries":
                Back("#DFF2E5");Path("M26,18 V8 L37,7 Q36,14 26,13 M24,16 Q20,6 11,9 Q11,18 24,16",mint,ink);
                Dot(16,23,8,clay,ink,2);Dot(31,22,8,apple,ink,2);Dot(24,32,8,plum,ink,2);
                Dot(14,21,2,milk);Dot(29,19,2,milk);Dot(21,29,2,milk);break;
            case "nuts":
                Back("#DFF2E5");Path("M15,9 Q35,23 20,36 Q1,33 15,9Z",tan,ink,2);
                Path("M35,14 Q42,39 24,39 Q17,24 35,14Z",amber,ink,2);Line(14,17,17,29,sand,2);Line(27,33,36,22,Brown,2);break;
            case "ink":
                Back("#DFF2E5");Box(17,8,14,14,blue,3,ink,2);Box(15,6,18,8,tan,2,ink,2);
                Box(9,19,30,21,"#344F87",5,ink,2);Box(13,24,22,11,Cream,1);
                Path("M24,25Q33,34 24,34Q15,34 24,25Z",blue);break;
            case "cloth":
                Back("#DFF2E5");Box(9,20,30,17,blue,3,ink,2);Box(6,13,31,17,sky,3,ink,2);
                Path("M11,17H33 M11,25H33 M15,14V28 M26,14V28",null,milk,2);break;
            case "clay":
                Back("#DFF2E5");Path("M5,31 L12,14 25,10 38,15 42,33 29,39 12,36Z",tan,ink,2);
                Path("M12,16L31,20 37,16 M13,35L16,23 28,22 M34,23L31,35",null,sand,2);break;
            case "brass":
                Back("#DFF2E5");Path("M8,21L28,9 40,24 20,38 8,32Z",tan,ink,2);
                Path("M7,18L28,7 41,22 19,33Z",amber,ink,2);Dot(26,18,5,sand,Brown);Line(11,19,18,27,milk,2);break;
            case "net":
                Back("#DFECF9");Line(7,40,24,23,tan,4);Oval(27,21,13,14,sky,ink,2);
                Path("M18,12L36,30 M15,19L29,34 M24,8L40,23 M37,14L21,31 M31,9L16,23",null,milk,1.5);break;
            case "case":
                Back("#DFECF9");Box(17,8,14,14,blue,3,ink,2);Parcel("#577A93",sky);
                Line(33,13,33,38,ink,3);break;
            case "chest":
                Back("#DFECF9");Box(17,6,14,14,sand,4,ink,2);Box(9,12,30,26,tan,5,ink,2);
                Line(15,13,15,37,sand,3);Line(33,13,33,37,sand,3);Dot(14,40,3,ink);Dot(34,40,3,ink);Tick(24,24,amber);break;
            case "tongs":
                Back("#DFECF9");Path("M31,11L12,32 Q12,43 21,36L38,15",null,ink,5);
                Path("M31,11L12,32 Q12,43 21,36L38,15",null,amber,2);Dot(32,10,4,peach,ink);Dot(39,16,4,peach,ink);break;
            case "tube":
                Back("#DFECF9");Path("M7,30 L30,7 41,17 18,41Z",amber,ink,2);
                Path("M25,12L36,22 M12,25L23,36",null,tan,4);Oval(35,12,7,5,milk,ink,2);Dot(35,12,2,ink);
                Path("M11,29 Q1,16 22,16",null,sea,2);break;
            case "lupe":
                Back("#DFECF9");Line(24,25,38,38,ink,9);Line(27,28,38,38,tan,5);
                Dot(19,19,13,amber,ink,2);Dot(19,19,10,sky,ink);Path("M13,18 Q16,11 20,13",null,milk,3);break;
            default: Symbol("shell");break;
        }
    }
}
