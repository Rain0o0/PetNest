using System.Windows;
using System.Windows.Media;

namespace PetNest.Harbor;

internal sealed partial class Drawing
{
    internal void Cancellation(double x,double y,int mark,DateOnly day,bool reverse)
    {
        var ink=PostalPrint.Inks[mark];
        dc.PushTransform(new RotateTransform(-13,x,y));
        Under(x,y,reverse?1:.89,()=>
        {
            Dot(0,0,43,"#EBFFF9D8",ink,2.6);
            Dot(0,0,38,"Transparent",ink,1.2);
            for(int i=-1;i<=1;i++)
            {
                if(!reverse) Under(-106,10*i,1,()=>Path("M0,0 Q10,-6 21,0 T42,0 T63,0",null,ink,2.3));
                Dot(-33,6*i,1.2,ink);
                Dot(33,6*i,1.2,ink);
            }
            if(mark==0)
            {
                for(int i=0;i<3;i++) Under(-18,-21+i*6,1,()=>Path("M0,0 Q5,-5 9,0 T18,0 T27,0 T36,0",null,ink,2.2));
            }
            else if(mark==1)
            {
                for(int i=0;i<5;i++)
                {
                    dc.PushTransform(new RotateTransform(72*i,0,-17));
                    Oval(0,-24,4.8,6.8,ink);
                    dc.Pop();
                }
                Dot(0,-17,4,Cream);
            }
            else Path("M0,-33 L4,-21 18,-17 4,-14 0,-3 -4,-14 -18,-17 -4,-21 Z",ink);
            Caption(0,7,day.ToString("MM.dd"),17,ink);
            Line(-25,-2,25,-2,ink,1.3);
            Line(-25,18,25,18,ink,1.3);
            Caption(0,25,"港 湾",11,ink);
        });
        dc.Pop();
    }

    internal void Poster(Ticket card)
    {
        int k=card.Chapter;
        bool night=k==2;
        var sky=k switch {0=>("#80D1D4","#F7E5B6"),1=>("#F49273","#FFDEA4"),_=>("#172B50","#4F8098")};
        dc.DrawRectangle(Fade(sky.Item1,sky.Item2),null,new Rect(10,10,448,211));
        int sun=card.Id switch {"tower"=>266,"green"=>78,"kitchen"=>94,"library"=>274,"sound"=>220,_=>125};
        Dot(sun,72,39,"#48FFF0CA");
        Dot(sun,72,32,night?"#FFEFBE":"#FFFFD3");
        if(night)
        {
            Dot(sun-11,63,27,"#233E62");
            for(int i=0;i<38;i++)
            {
                double px=21+(i*173+i*i*7)%430,py=22+(i*i*11+i*31)%69;
                if(Math.Abs(px-sun)>41) Dot(px,py,i%6==0?2:.85,Cream);
            }
        }
        else
        {
            Cloud(28,48,1.15); Cloud(202,61,.75); Cloud(247,26,1.12);
            Gull(145,36,1,Navy); Gull(182,49,.62,Navy);
        }
        Path("M0,128 Q55,66 115,102 Q184,70 267,117 Q341,74 467,109 L467,153 0,155 Z",night?"#31516A":"#80AEA2");
        Path("M0,119 Q90,96 176,131 Q294,76 365,121 Q421,96 467,119 L467,153 0,155 Z",night?"#203759":"#43877F");
        dc.DrawRectangle(Fade(night?"#396386":"#52BEB7",night?"#14364F":"#176780"),null,new Rect(10,130,448,92));
        WaterLines(455,86,134,64);
        for(int i=0;i<9;i++) Line(sun-24+i*5%23,133+i*6,sun+9+i*14%19,133+i*6,"#91FFEDAB",i%2+1);
        switch(card.Id)
        {
            case "tower":
                House("tower",118,177,1.49,night);
                for(int i=0;i<(k==1?3:5);i++)
                {
                    double x=221+39*i,y=181+Math.Sin(i)*12;
                    Dot(x,y,15,"#55FFBC58");
                    Dot(x,y,7,"#FFF9AE",Brown,1.8);
                    Line(x-9,y+4,x+9,y+4,Orange,3.6);
                    Line(x-6,y+10,x+6,y+10,"#98FFF3AB",2);
                }
                Under(301,90,.94,()=>Symbol("boat"));
                if(k==1) for(int j=0;j<5;j++) Cloud(30+81*j,93+j%2*17,1.9);
                Path("M8,185 Q61,157 84,186 L136,223 8,223 Z","#315964");
                Bush(35,200,2); Bush(98,220,1.55);
                break;
            case "ferry":
                House("ferry",301,129,1.18,night);
                Path("M0,170 L468,135 468,225 0,225Z","#86543E");
                for(int i=0;i<13;i++) Line(i*41,166-i*3,i*41+29,225-i*3,"#B87C55",10);
                Line(6,181,468,146,Navy,5);Line(6,214,468,179,Navy,6);
                for(int i=0;i<=k;i++)
                {
                    int origin=120*i+13;
                    dc.PushTransform(new RotateTransform(-4.2,origin,181-i*9));
                    Under(origin,181-i*9,1,()=>
                    {
                        Box(2,-65,116,60,i==k?"#C34838":"#248582",9,Navy,2);
                        Box(-2,-70,124,9,"#2A4B55",4,Navy);
                        Box(3,-23,114,7,"#F5D27B");
                        for(int w=0;w<4;w++) GlassPane(10+26*w,-55,20,25,night);
                        foreach(int x in new[]{20,95})
                        {
                            Dot(x,-2,10,Navy);Dot(x,-2,5,"#839398");
                        }
                    });
                    dc.Pop();
                }
                if(k==1)
                {
                    Box(315,158,41,36,"Transparent",6,Brown,5);
                    Box(294,166,86,41,"#C8824B",6,Navy,2.5);
                    Line(312,167,312,206,Cream,6);Line(361,167,361,206,Cream,6);
                }
                Bush(410,214,2.8); Bush(451,208,2.1);
                break;
            case "green":
                Path("M0,163 C153,139 183,170 316,124 Q402,107 470,135 L470,225 0,225 Z","#599366");
                Tree(62,170,2.2); Tree(129,158,1.8,true);
                House("green",226,164,1.45,night);
                Tree(338,152,2.6); Bush(400,171,3);
                Path("M10,190 Q148,147 236,202 Q332,166 460,179 L460,224 10,224 Z","#2B6852");
                for(int i=0;i<21;i++)
                {
                    double x=17+i*22,y=176+i*37%41;
                    Line(x,y,x+4,y+24,"#AAC570",3.7);
                    if(k==0 && i%3!=0) { Oval(x-2,y+8,7,4,"#88C985"); continue; }
                    for(int p=0;p<5;p++) Dot(x+Math.Cos(p*1.257)*6,y+Math.Sin(p*1.257)*6,5,
                        i%2==0?"#FFF9C5":k==1?"#FD946C":"#F3BECC");
                    Dot(x,y,4.4,"#EDA039");
                }
                break;
            case "kitchen":
                House("kitchen",265,150,1.39,night);
                Cottage(378,143,1.29,"#CF6A43",night);
                Tree(414,163,1.46);
                Path("M0,146 L468,183 468,225 0,225Z","#FFEDC8");
                for(int i=0;i<11;i++) Line(21+45*i,152+i*3,43+45*i,232,"#66CA5946",14);
                Line(14,179,449,211,"#77D2654D",13);
                Oval(139,186,89,28,"#9F5137",Navy,2);
                Oval(139,181,89,23,"#E49452",Brown,2);
                for(int i=0;i<3+k;i++) Under(61+27*i,129+17*(i%2),1.16,()=>Symbol("kitchen"));
                Box(295,151,45,39,Cream,6,Navy,2);
                Box(337,157,18,25,"Transparent",7,Navy,4);
                Oval(317,151,22,6,"#A15C3F",Navy,2);
                Path("M311,138 Q303,130 311,122 T311,106 M324,138 Q337,131 325,117",null,"#CBFFFAE6",3);
                break;
            case "sound":
                Path("M0,145 Q50,92 227,160 Q187,214 0,221Z","#427D70");
                House("sound",119,175,1.54,night);
                for(int i=0;i<5;i++) Under(0,i*11,1,()=>Path("M208,82 C277,135 338,55 472,116",null,Cream,1.55));
                for(int i=0;i<4+k;i++) Under(197+42*i,66+7*((i+k*3)%5),.93,()=>Symbol("sound"));
                Under(290+k*27,146,.97,()=>Symbol("boat"));
                Bush(24,204,2); Bush(122,226,2.65); Tree(34,164,2.7);
                break;
            case "library":
                Cottage(387,140,1.19,"#B76348",night);
                House("library",146,151,1.4,night);
                Tree(50,147,1.98);
                Box(0,165,468,58,"#935A40");
                Line(5,188,460,188,"#71472F",3);
                Path("M117,158 Q173,137 222,163 Q262,136 330,151 L363,211 Q279,198 222,218 Q168,202 88,216Z","#FDEAC4",Navy,3);
                Line(222,165,222,216,Brown,2);
                for(int i=0;i<5;i++) Under(-i*3,i*8,1,()=>Path("M136,162 Q174,151 211,166",null,"#B89466",1.5));
                Under(254,154,.94,()=>Symbol(k==0?"ferry":k==1?"green":"library"));
                Path("M181,181 L195,181 188,222 181,211 174,222 Z","#B8463D");
                Box(365,150,64,43,"#E7B56F",9,Navy,2);
                for(int i=0;i<4;i++) Line(378+12*i,111+i*7,380+12*i,154,i%2==0?Orange:"#EAC948",6);
                break;
        }
    }
}
