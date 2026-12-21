using UnityEngine;

namespace JohnsWarriors.Presentation
{
    // Paint the static cross section once in 40 pixels per world unit.
    internal sealed class GuildHall
    {
        const int W=1080,H=520;
        const int Ink=0x211927, Timber=0x4a2a28, Oak=0x905237, Gold=0xe6ae61, Light=0xffefad;
        readonly Color32[] pixels=new Color32[W*H];

        void Box(int x,int y,int w,int h,int rgb)
        {
            var color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            for(int j=y;j<y+h;j++) System.Array.Fill(pixels,color,j*W+x,w);
        }

        void Beam(int x,int y,int w,int h)
        {
            Box(x,y,w,h,Ink);
            Box(x+2,y+2,w-4,h-4,Timber);
            Box(x+2,y+h-4,w-4,2,Oak);
            Box(x+3,y+2,2,h-5,Oak);
        }

        void Lamp(int x,int y)
        {
            for(int j=-48;j<=48;j++) for(int i=-48;i<=48;i++){
                float t=1-(i*i+j*j)/2304f;
                if(t>0){
                    int n=(y+j)*W+x+i;
                    pixels[n]=Color32.Lerp(pixels[n],new Color32(255,161,46,255),t*t*.56f);
                }
            }
            Box(x-7,y-10,14,22,Timber);
            Box(x-5,y-7,10,15,Gold);
            Box(x-3,y-5,6,11,Light);
            Box(x-9,y+9,18,3,Ink);
        }

        void Window(int x,int y)
        {
            Beam(x,y,48,78);
            for(int k=0;k<3;k++){
                int a=x+5+13*k;
                Box(a,y+6,11,57,0x56849b);
                Box(a,y+35,11,28,0x8dc0c2);
                Box(a+2,y+63,7,6,0xb3d9cd);
                Box(a+4,y+69,3,3,Light);
                Box(a,y+30,11,3,Timber);
            }
            Beam(x-5,y-6,58,9);
        }

        void Room(int x,int y,int id)
        {
            int wall=new[]{0x435164,0x335862,0x874632,0x664257,0x604347,0x51536a}[id];
            Box(x,y,360,140,wall);
            for(int i=0;i<360;i+=24) Box(x+i,y,2,140,0x392c39);
            Box(x,y,360,41,Timber);
            Beam(x,y+38,360,8);
            Beam(x,y+129,360,10);
            for(int i=0;i<2;i++){
                int a=x+42+226*i;
                Window(a,y+47);
                Beam(a-25,y,12,136);
                Lamp(a+102-156*i,y+84);
            }
            for(int i=0;i<32;i++){
                int a=x+180-i;
                Box(a,y+49+i,2*i+1,1,Gold);
                Box(a,y+111-i,2*i+1,1,Gold);
            }
            Box(x+159,y+60,43,41,wall);
            // Facility insignia on the back wall.
            int cx=x+180,cy=y+80;
            if(id==4){
                for(int j=-14;j<=14;j++){
                    int r=(int)Mathf.Sqrt(196-j*j);
                    Box(cx-r,cy+j,2*r+1,1,Light);
                    Box(cx-r+8,cy+j+4,2*r+1,1,wall);
                }
            }
            if(id==2){
                for(int j=0;j<10;j++) Box(cx-7-j,cy-10+j,15+2*j,1,Light);
                Box(cx-16,cy+1,33,3,Gold);
                for(int k=-8;k<=8;k+=8) Box(cx+k,cy+7,3,8,Light);
            }
            if(id==3){
                Box(cx-12,cy-13,20,23,Gold);
                Box(cx+8,cy-8,8,16,Light);
                Box(cx+8,cy-5,5,10,wall);
                Box(cx-14,cy+7,24,6,Light);
                Box(cx-8,cy-9,3,13,Light);
            }
            if(id==0){
                Box(cx-3,cy-14,6,25,Light);
                Box(cx-12,cy-7,24,4,Gold);
                Box(cx-1,cy+11,2,4,Light);
            }
            if(id==5){
                Box(x+175,y+65,11,31,Light);
                Box(x+165,y+75,31,11,Light);
            }
            if(id==0){
                for(int i=0;i<3;i++){
                    int a=x+56+i*120;
                    Beam(a-5,y,10,48);
                    for(int d=23;d>=5;d-=6)
                        for(int j=-d;j<=d;j++){
                            int r=(int)Mathf.Sqrt(d*d-j*j);
                            Box(a-r,y+48+j,2*r+1,1,d%12==11?0xb04e39:0xf4ce93);
                        }
                }
            } else if(id==4 || id==5){
                for(int i=0;i<3;i++){
                    int a=x+18+i*113;
                    Beam(a,y,99,24);
                    Box(a+4,y+21,91,12,0xefd4a6);
                    Box(a+23,y+17,72,17,id==4?0x566c91:0x74a999);
                    Box(a+24,y+17,4,17,Light);
                    Beam(a,y,9,42);
                }
            } else if(id==1){
                Beam(x+132,y,96,95);
                for(int i=0;i<2;i++){
                    Box(x+138+i*43,y,40,87,Oak);
                    Box(x+170+i*14,y+35,5,5,Gold);
                }
            } else {
                for(int i=0;i<3;i++){
                    int a=x+34+i*112;
                    Beam(a+8,y,11,32);
                    Beam(a+60,y,11,32);
                    Beam(a,y+25,80,12);
                    Box(a+14,y+37,11,11,Gold);
                    Box(a+12,y+47,15,3,Light);
                    Box(a+50,y+37,10,16,0x498778);
                    Box(a+53,y+53,4,6,Gold);
                }
                if(id==3) for(int i=0;i<2;i++){
                    int a=x+100+120*i;
                    Beam(a,y,40,105);
                    for(int j=12;j<100;j+=22){
                        for(int k=0;k<3;k++) Box(a+6+10*k,y+j,7,14,k==1?Gold:0x609778);
                        Beam(a,y+j-7,40,8);
                    }
                }
            }
        }

        public Sprite Build()
        {
            for(int f=0;f<3;f++){
                int y=44+160*f;
                Box(14,y-20,1052,160,Ink);
                Box(380,y,320,116,0x39303e);
                for(int j=0;j<7;j++)
                    for(int k=0;k<9;k++) Box(382+k*35+j%2*16,y+j*16,32,14,0x493c47);
                Room(20,y,2*f);
                Room(700,y,2*f+1);
                for(int a=380;a<=700;a+=320){
                    Beam(a-6,y+79,12,61);
                    Beam(a-16,y+76,32,10);
                    int lamp=a==380?426:654;
                    Box(lamp,y+71,2,50,Ink);
                    Lamp(lamp,y+69);
                }
                Beam(16,y+134,1048,10);
                Box(20,y-13,1040,19,Oak);
                for(int k=20;k<1050;k+=39) Box(k,y-11,2,15,Timber);
                Box(18,y-14,1044,3,Gold);
                Beam(12,y-26,1056,13);
                Beam(10,y-16,13,160);
                Beam(1057,y-16,13,160);
            }
            for(int f=0;f<2;f++){
                for(int j=0;j<20;j++){
                    int a=474+(f==0?j:19-j)*132/20,b=44+160*f+j*8;
                    Box(a-3,b-13,13,18,Ink);
                    Box(a-2,b-5,12,8,Oak);
                    Box(a-2,b+2,12,2,Gold);
                }
            }
            var tex=new Texture2D(W,H,TextureFormat.RGBA32,true);
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return Sprite.Create(tex,new Rect(0,0,W,H),Vector2.one*.5f,40,0,SpriteMeshType.FullRect);
        }
    }
}
