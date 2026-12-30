using System;
using System.Runtime.InteropServices;
using System.Threading;

public class Program{
    /* Work only on the visible client pixels. Reuse buffers for all frames. */
    struct Ring {
        public int x,y,rx,ry,score;
        public bool blue;
        public int kind;public bool hot,packed;
    }
    struct Box {
        public int x1,y1,x2,y2,n;
    }
    int w,h,footX,footY;bool calibrated;
    int[] pix,queue;
    int[] mask;
    int[] sectors=new int[4];

    int[] circle={1000,981,924,831,707,556,383,195,0,-195,-383,-556,-707,-831,-924,-981,-1000,-981,-924,-831,-707,-556,-383,-195,0,195,383,556,707,831,924,981};
    int Min(int a,int b){return a<b?a:b;}
    int Max(int a,int b){return a>b?a:b;}
    int Abs(int a){return a<0?-a:a;}
    int Red(int p){return (p>>16)&255;}
    int Green(int p){return (p>>8)&255;}
    int Blue(int p){return p&255;}
    bool Inside(int x,int y){return x>=0&&y>=0&&x<w&&y<h;}
    int At(int x,int y){return pix[y*w+x];}
    bool Sun(int r,int g,int b){
        return (top?g>=217&&r>=106&&b>=54&&g>r+11:g>=226&&r>=112&&b>=55&&g-r>=15)&&b<=205&&r-b>=13&&g-b>=38;
    }
    int Level(int p,int bit){
        if(bit==32768)return Sun(Red(p),Green(p),Blue(p))?32768:0;
        int g=Green(p),r=Red(p),b=Blue(p);
        if(g<148||r<60||g-r<15||g-b<22||r+60<b||r*100<g*32)return 0;
        if(g>=204&&r>=75&&r*100>=g*36)return 7;
        return g>=163?6:4;
    }
    /* Store all three brightness thresholds in one mask. */
    int Span(int i,int width,int bit,int n){
        int row=i/width*width,end=row+width;
        while(i>row&&(mask[i-1]&bit)!=0)i--;
        while(i<end&&(mask[i]&bit)!=0){
            mask[i]&=~bit;
            queue[n++]=i++;
        }
        return n;
    }
    Box Flood(int start,int width,int height,int bit){
        Box box=new Box();
        int n=Span(start,width,bit,0),k=0;
        box.x1=width;box.y1=height;
        while(k<n){
            int left=queue[k++],right=left,y=left/width,row=y*width;
            while(k<n&&queue[k]==right+1&&right<row+width-1)right=queue[k++];
            box.x1=Min(left-row,box.x1);box.x2=Max(right-row,box.x2);
            box.y1=Min(y,box.y1);box.y2=Max(y,box.y2);
            left=Max(left-1,row);right=Min(right+1,row+width-1);
            for(int j=-width;j<=width;j+=2*width){
                if(left+j<0||right+j>=width*height)continue;
                for(int s=left+j;s<=right+j;s++)if((mask[s]&bit)!=0)n=Span(s,width,bit,n);
            }
        }
        box.n=n;
        return box;
    }
    /* Test the annulus, the two types of center and the surrounding field. */
    Ring Fit(int x,int y,int rx,int ry,int bit){
        Ring t=new Ring();
        if(!Inside(x,y)||x<w*3/10&&y<h/4&&rx<h/18)return t;
        int hits=0,inner=0,blue=0,core=0,dark=0,outer=0,contrast=0,rim=0,edge=0;
        for(int i=0;i<4;i++)sectors[i]=0;
        for(int i=0;i<32;i++){
            int dx=rx*circle[i],dy=ry*circle[(i+24)%32],a=0,light=0;
            for(int j=61;j<=89;j+=14){
                int p=At(x+dx*j/100000,y+dy*j/100000),level=Level(p,bit);
                if((level&bit)!=0)a++;
                light+=Green(p);
                rim+=level&1;
            }
            light/=3;
            if(a>=2){hits++;sectors[i/8]++;}
            int frac=bit==32768?295:425;int q=At(x+dx*frac/1000000,y+dy*frac/1000000);
            int b=Blue(q),g=Green(q),r=Red(q);
            bool water=(b>95&&b>g+12&&b>r+36)||(b>=104&&b+22>g&&b>r+47);
            if(water)blue++;
            if(g>r+21&&g>b+16&&g<230)core++;
            if(g<157&&g>r+14&&g>b+12)dark++;
            if((Level(q,bit)&bit)!=0)inner++;
            if(light>g+(bit==4?8:20)||water)contrast++;
            int ox=x+dx*113/100000,oy=y+dy*113/100000;
            if(Inside(ox,oy)){
                int outside=At(ox,oy);
                if((Level(outside,bit)&bit)!=0)outer++;
                if(a>=2&&light>Green(outside)+14)edge++;
            }
        }
        int quadrants=0;
        for(int i=0;i<4;i++)if(sectors[i]>=3)quadrants++;
        if(bit==32768){
            if((rx<9||ry<7||ry*10<rx*4||rx<h/22&&(hits<22||inner>7||edge<16))||ry>rx+(top?rx/5:0)||y<h/6||y>h*85/100||rx>h*2/5)return t;
            if(hits<15||outer>8||inner>15||hits-inner<6||contrast<6||edge<9||quadrants<3)return t;
            t.hot=true;t.blue=blue>=5;t.score=Min(166,82+hits*2+edge+contrast-outer-inner);
            t.rx=rx;t.ry=ry;t.x=x;t.y=top?y:y-Min(ry/10,Max(0,rx-ry)*ry*2/h);
            return t;
        }
        bool broken=hits<(bit==1?16:18)||quadrants<3||outer>11||contrast<13||inner>16||hits-inner<5||blue+core<6;
        if(broken&&(bit==4||hits<13||quadrants<3||outer>10||contrast<9||edge<12||inner>16||hits-inner<4))return t;
        int brown=0,pale=0,ink=0,step=Max(1,rx/36);
        for(int j=Max(0,y-ry*91/100);j<Min(h,y+ry/6);j+=step){
            for(int i=Max(0,x-rx*71/100);i<Min(w,x+rx/5);i+=step){
                int p=At(i,j),r=Red(p),g=Green(p),b=Blue(p);
                if(r>=66&&r<222&&r>g+14&&r>b+27&&g>b+4)brown++;
                if(b>122&&g>122&&r>110&&Abs(r-g)<32&&Abs(b-g)<32)pale++;
                if(r<73&&g<88&&b<70)ink++;
            }
        }
        bool icon=brown>=3&&pale>=2&&ink>=2;
        if(broken&&!icon&&blue<6&&dark<8)return t;
        if(bit==4&&(edge<18||contrast<16||brown<5||pale<4||ink<4||outer>6||hits<24||quadrants<4||inner>9))return t;
        if(bit!=1&&rim<20&&blue<5&&(!icon||dark<4))return t;
        if(!icon&&blue<5&&dark<5&&(hits<24||rim<58||core<12||bit!=1))return t;
        int quality=hits*3+contrast+Min(14,core+blue)+(icon?16:0)+Min(10,blue)+rim/5-outer*2-inner;
        if(quality<(broken?90:94))return t;
        if(rx<h/17&&quality<113||top&&rx<h/30&&blue<5&&quality<141)return t;
        if(y>h*85/100&&rx<h/14&&blue<5&&quality<132)return t;
        if(y<h/9&&rx<h/15)return t;
        t.score=bit==4?Min(quality,125):quality;
        t.x=x;t.y=top?y:y-Min(ry/8,Max(0,rx-ry)*ry*2/h);
        t.rx=rx;t.ry=ry;t.blue=blue>=5;
        return t;
    }
    /* kind 0 is Combo, 1 is the green landing disk, 2 is a Haste token.
       The entire visible client is classified on every call, even mid-run. */
    bool onlyCombo;
    int disks,whites,glow,sample,neutral,vivid;
    bool OnField(int x,int y){
        return !field||x>=lx-h/10&&x<=hx+h/10&&y>=ly-h/8&&y<=hy+h/10;
    }
    Ring Find(){
        Ring t=Combo();
        if(onlyCombo||t.score>=134)return t;
        if(top&&vivid>h){
            Ring patch=Cluster();
            if(patch.score>0&&(t.score==0||patch.rx>t.rx*2))return patch;
        }
        if(t.score!=0)return t;
        if(vivid>=44)t=Other(5);
        if(t.score==0&&disks>=40)t=Other(1);
        if(t.score==0&&glow>=32)t=Other(3);
        if(t.score==0&&vivid>=40)t=Other(6);
        if(t.score==0)t=Figure();
        if(t.score==0)t=Other(7);
        if(t.score==0&&neutral>=12)t=Other(4);
        if(t.score==0&&whites>=12&&whites!=neutral)t=Other(2);
        if(t.kind==2&&(Max(t.rx,t.ry)<h/96||t.x<w/4&&t.y<h/4||field&&(t.x<lx||t.x>hx)))return new Ring();
        return t;
    }
    Ring Cluster(){
        Ring t=new Ring();
        int a=w,b=0,c=h,d=0,n=0,s=Max(2,h/130),v=s*w;
        for(int y=s;y<h-s;y+=s)for(int x=s;x<w-s;x+=s){
            int i=y*w+x;
            if((mask[i]&mask[i-s]&mask[i+s]&mask[i-v]&mask[i+v]&524288)==0)continue;
            n++;a=Min(a,x);b=Max(b,x);c=Min(c,y);d=Max(d,y);
        }
        int rx=(b-a)/2+s,ry=(d-c)/2+s;
        if(n<29||rx<h/19||rx>h/5||ry*10<rx*6||ry*10>rx*14||n*s*s*7<rx*ry)return t;
        t.x=(a+b)/2;t.y=(c+d)/2;
        if(t.y<h/7||t.y>h*86/100||!OnField(t.x,t.y))return t;
        t.packed=n*s*s<rx*ry*2;
        if(t.packed&&Abs(t.x-w/2)<rx&&ry<rx&&t.y<h/2)t.y+=rx-ry;
        t.rx=rx;t.ry=ry;t.kind=1;t.score=151;
        return t;
    }
    bool Lime(int p){
        int g=Green(p),r=Red(p),b=Blue(p);
        return g>=170&&r*100<=g*32&&b*100<=g*39&&Abs(r-b)<=49;
    }
    bool Soft(int r,int g,int b){
        if(g>=205&&g-r>=75&&g-b>=66||g>=181&&g-r>=51&&g-b>=47&&b-r<=49&&r-b<=(g<195?9:14))return true;
        return sample!=0&&g>=144&&g-r>14&&g-b>15&&Abs(g-Green(sample))<=28&&Abs(r-Red(sample))<=31&&Abs(b-Blue(sample))<=31;
    }
    void Pick(int x,int y){
        if(!Inside(x,y))return;
        int p=At(x,y);
        if(Green(p)>Max(Red(p),Blue(p))+18&&Green(p)>150)sample=p;
    }
    bool DiskPixel(int p,bool broad){
        return broad?Soft(Red(p),Green(p),Blue(p)):Lime(p);
    }
    int Ordinary(int x,int y,int rx,int ry,bool broad){
        if(x<w/4&&y<h/4&&ry*4<rx*3||y<h/8||y>h*93/100||y<h/5&&Abs(x-w/2)<w/6)return 0;
        bool round=top&&rx>=h/35&&Abs(rx-ry)*10<=rx;
        bool small=!round&&sample==0&&(rx<h/18&&ry<h/20||ry<h/27&&y>h*7/10);
        if(sample==0&&rx<h/10&&(rx<Max(8,h/50)||ry<Max(7,h/72)||ry*5<rx*2))return 0;
        int rim=0,inner=0,edge=0,outer=0,bright=0,flat=0,yellow=0;
        for(int i=0;i<4;i++)sectors[i]=0;
        for(int i=0;i<32;i++){
            int dx=rx*circle[i],dy=ry*circle[(i+24)%32];
            int a=At(x+dx*80/100000,y+dy*80/100000);
            int b=At(x+dx*54/100000,y+dy*54/100000);
            int c=At(x+dx*32/100000,y+dy*32/100000);
            int q2=At(x-dx*54/100000,y-dy*54/100000);
            if(Red(b)*2>Green(b)&&Blue(b)>=95&&Red(b)>Blue(b)+14)yellow++;
            if(Green(b)>=219&&Blue(b)-Red(b)<74&&Abs(Red(b)-Red(q2))+Abs(Blue(b)-Blue(q2))+Abs(Green(b)-Green(q2))<60)flat++;
            if(DiskPixel(c,broad))inner++;
            if(DiskPixel(a,broad)&&DiskPixel(b,broad)){rim++;sectors[i/8]++;}
            else if(DiskPixel(At(x+dx*68/100000,y+dy*68/100000),broad)&&(DiskPixel(a,broad)||DiskPixel(b,broad))){rim++;sectors[i/8]++;}
            if(Green(a)>=211)bright++;
            int xx=x+dx*117/100000,yy=y+dy*117/100000;
            if(Inside(xx,yy)){
                int q=At(xx,yy);
                if(DiskPixel(q,broad)&&Green(q)+17>=Max(Green(a),Green(b)))outer++;
                if(Max(Green(a),Green(b))>Green(q)+(sample==0?22:14)||(Green(b)>=216&&DiskPixel(b,broad)&&Green(b)-Max(Red(b),Blue(b))>Green(q)-Max(Red(q),Blue(q))+56))edge++;
            }
        }
        int quads=0;
        for(int i=0;i<4;i++)if(sectors[i]>=3)quads++;
        if(sample==0&&(yellow>17||broad&&rx<h/12&&flat<(round?11:16)||rx<10&&flat<25))return 0;
        if(small&&(bright<19||rim<23||inner<16||edge<18||outer>5))return 0;
        if(sample==0&&bright<12&&inner<16)return 0;
        if(quads<3||rim<17||edge<14||outer>9||(bright<11&&edge<20))return 0;
        if(inner<8&&(rim<22||edge<18||outer>5))return 0;
        if(!round&&sample==0&&rx<h/12&&(rim<21||edge<17||inner<12))return 0;
        return Min(155,3*rim+inner+edge+bright/2-outer);
    }
    /* A white token is a rotating coin. Compare its contrast pattern
       in normalized coordinates, accounting for the changing width. */
    int[] cells=new int[81];
    int[] example=new int[81];
    bool trained;
    int Profile(Box box){
        int bw=box.x2-box.x1+1,bh=box.y2-box.y1+1;
        if(bw<6||bh<5||bw*10<bh*4||bh*37<bw*10||bw>Max(42,h/5)||bh>Max(42,h/5))return 0;
        if(box.n*100<bw*bh*18||box.n*100>bw*bh*90)return 0;
        int light=0,low=255,gray=0,inside=0,centerGray=0;
        for(int j=0;j<9;j++)for(int i=0;i<9;i++){
            int p=At(box.x1+(2*i+1)*bw/18,box.y1+(2*j+1)*bh/18);
            int r=Red(p),g=Green(p),b=Blue(p),v=(r+g*2+b)/4;
            int k=j*9+i;
            cells[k]=v;
            if((i-4)*(i-4)+(j-4)*(j-4)>18)continue;
            inside++;
            int tint=Max(r,Max(g,b))-Min(r,Min(g,b));
            if(tint<=33&&(i-4)*(i-4)+(j-4)*(j-4)<=4)centerGray++;
            if(tint<=55){
                gray++;
                if((i-4)*(i-4)+(j-4)*(j-4)<=10){light=Max(light,v);low=Min(low,v);}
            }
        }
        int range=light-low;
        if(!trained&&centerGray<11)return 0;
        if(centerGray<8||gray*100<inside*65||light<118||range<36)return 0;
        int dark=0;
        for(int i=0;i<81;i++){
            cells[i]=Min(100,Max(0,(light-cells[i])*100/range));
            int x=i%9-4,y=i/9-4;
            if(x*x+y*y<=18&&cells[i]>=50)dark++;
        }
        if(dark<6||dark>42)return 0;
        if(!trained){
            int marks=0,neutralFace=0,whiteFace=0;
            for(int j=0;j<9;j++)for(int i=0;i<9;i++){
                if((i-4)*(i-4)+(j-4)*(j-4)>16)continue;
                int p=At(box.x1+(2*i+1)*bw/18,box.y1+(2*j+1)*bh/18);
                int r=Red(p),g=Green(p),b=Blue(p);
                if(Max(r,Max(g,b))-Min(r,Min(g,b))>29)continue;
                neutralFace++;
                if(cells[j*9+i]>=50&&g>=39&&g<=173)marks++;
                if(cells[j*9+i]<=20&&g>=119)whiteFace++;
            }
            if(neutralFace<44||marks<9||whiteFace<16||marks*10<dark*6)return 0;
        }
        return 1;
    }
    int Spot(int x,int y,int flip){
        return cells[y*9+(flip==0?x:8-x)];
    }
    int Runner(int flip){
        int head=Max(Spot(4,1,flip),Spot(5,1,flip));
        int body=(Spot(4,3,flip)+Spot(4,4,flip)+Max(Spot(4,5,flip),Spot(3,5,flip)))/3;
        int left=Max(Spot(2,3,flip),Spot(2,4,flip));
        int right=Max(Spot(6,3,flip),Spot(7,3,flip));
        int leg=Max(Spot(2,6,flip),Spot(2,7,flip));
        int knee=Max(Spot(5,6,flip),Spot(5,7,flip));
        int space=(Spot(2,2,flip)+Spot(6,2,flip)+Spot(1,5,flip)+Spot(7,5,flip)+Spot(6,6,flip)+Spot(3,7,flip))/6;
        if(head<32||body<40||leg<24||knee<24||left+right<50||space>42)return 0;
        int score=(head+body*3+left+right+leg+knee)/8-space;
        return score>=33?Min(139,80+score):0;
    }
    int Compare(){
        int error=0,reverse=0;
        for(int i=0;i<81;i++){
            int x=i%9-4,y=i/9-4;
            if(x*x+y*y>18)continue;
            error+=Abs(example[i]-cells[i]);
            reverse+=Abs(example[i]-cells[i-2*x]);
        }
        int diff=Min(error,reverse)/61;
        return diff<=23?139-diff:0;
    }
    bool Learn(int x,int y){
        if(!Inside(x,y))return false;
        return PickToken(x,y,256)||PickToken(x,y,16);
    }
    bool PickToken(int x,int y,int bit){
        int winner=0;
        for(int i=0;i<w*h;i+=2){
            if((mask[i]&bit)==0)continue;
            Box b=Flood(i,w,h,bit);
            if(x<b.x1-3||x>b.x2+3||y<b.y1-3||y>b.y2+3||Profile(b)==0)continue;
            if(b.n<=winner)continue;
            winner=b.n;
            for(int j=0;j<81;j++)example[j]=cells[j];
        }
        if(winner>0)trained=true;
        return winner>0;
    }
    /* Compare the dark figure independently of the bright coin edge.
       Each group of 11 rows is a silhouette, in normalized coordinates. */
    const string models="060>0?`7h?XOP3`3k1O3V1P7PO`Oh7\\OP3P3`3O7H3P10>0>0?`7hO\\O`3`1k1_1R1060?0?h7X7PO`3a3o343P104040L`?`?0?P7k3k343010<0<0N`?`?8OP7`7`7O7010>0>0303PNPNP1P1K1K1410N0N0>`7`78OP3`3`3O3<3P3P3P3lCT?`3`3H3O3P3P0`1`3`Ch?d3`3`3`3H6O3010307h7X3P7P;a1N1<1P1P0h1h1hAh?n3b3b3`6`<H6O6020>h?P7P7aGj9l101`1`0h1h1h1o?o?`;`3HNHN`5P1`0`0`0o?o?P9P3`O`O`6P0P3P3P3P3hG\\=`1`1g3N3`1`0`0`0`0k7^=P3P3`K`NP2";
    int Pair(string data,int i){return data[i]-48+(data[i+1]-48)*64;}
    int Dist(int a){
        int n=0;
        while(a!=0){a&=a-1;n++;}
        return n;
    }
    int Shape(Box b){
        int bw=b.x2-b.x1+1,bh=b.y2-b.y1+1;
        for(int i=0;i<b.n;i++)mask[queue[i]]|=4096;
        int best=121;
        for(int j=0;j<11;j++){
            int y=b.y1+j*bh/11,y2=Max(y+1,b.y1+(j+1)*bh/11);
            int row=0,rev=0;
            for(int i=0;i<11;i++){
                int x=b.x1+i*bw/11,x2=Max(x+1,b.x1+(i+1)*bw/11),on=0;
                for(int yy=y;yy<y2;yy++)for(int xx=x;xx<x2;xx++)if((mask[yy*w+xx]&4096)!=0)on++;
                if(100*on>=46*(x2-x)*(y2-y)){row|=1<<i;rev|=1<<(10-i);}
            }
            cells[j]=row;cells[11+j]=rev;
        }
        int ink=0;
        for(int i=0;i<b.n;i++){mask[queue[i]]&=~4096;ink+=Green(pix[queue[i]]);}
        ink/=b.n;
        for(int k=0;k<187;k+=11)for(int m=0;m<22;m+=11){
            int d=0;
            for(int j=0;j<11&&d<best;j++)d+=Dist(cells[j+m]^Pair(models,2*(j+k)));
            best=Min(best,k>=143?bw<=13?d+8:30:k>=44&&k<88?d+(bw<=18?4:30):d);
        }
        if(best>22||bw<7&&best>10)return 0;
        int gray=0,paper=0,n=0,highlight=0;
        for(int j=0;j<11;j++)for(int i=0;i<11;i++){
            int dx=i-5,dy=j-5;
            if(dx*dx+dy*dy>32)continue;
            int p=At(b.x1+(2*i+1)*bw/22,b.y1+(2*j+1)*bh/22);
            int r=Red(p),g=Green(p),blue=Blue(p);
            if(Max(r,Max(g,blue))-Min(r,Min(g,blue))<=40){
                gray++;if(g>ink+31)paper++;if(g>ink+78&&g>=170)highlight++;
            }
            n++;
        }
        if(gray*100<85*n||paper*100<34*n||best>=19&&(bh<6||highlight*100<30*n))return 0;
        return best<=4?147-best:best<=16&&gray*100>=93*n&&paper*100>=38*n?144:141-best;
    }
    Ring Figure(){
        Ring t=new Ring();
        int best=-1000000;
        for(int bit=1024;bit<=16384;bit=bit==2048?16384:bit*2)for(int i=w*(h/7);i<w*(h*85/100);i+=2){
            if((mask[i]&bit)==0)continue;
            Box b=Flood(i,w,h,bit);
            int bw=b.x2-b.x1+1,bh=b.y2-b.y1+1;
            if(bw<Max(5,h/105)||bh<Max(4,h/125)||bw>Max(39,h/7)||bh>Max(39,h/7)||bw*10<bh*4||bh*27<bw*10||b.n*100<bw*bh*20||b.n*100>bw*bh*58)continue;
            int x=(b.x1+b.x2)/2,y=(b.y1+b.y2)/2;
            if(y<h*15/100||y>h*84/100||x<w/24||x>w*23/24)continue;
            if(!OnField(x,y))continue;
            int score=Shape(b);
            if(score==0)continue;
            int rank=score*5-Abs(x-w/2)-Abs(y-h/2);
            if(prev.kind==2&&Abs(x-prev.x)<Max(22,prev.rx)&&Abs(y-prev.y)<Max(22,prev.ry))rank+=110;
            if(rank<=best)continue;
            best=rank;t.x=x;t.y=y;t.rx=bw*2/3;t.ry=bh*2/3;t.score=score;t.kind=2;
        }
        return t;
    }
    /* Reflected, foreshortened coin faces from the reference clip. */
    int[] angles={0,36,88,61,58,12,12,0,32,108,121,126,16,28,16,60,61,31,23,3,0,0,44,112,127,60,90,0,0,32,120,57,63,72,4,16,52,56,31,15,38,0,0,0,72,113,62,50,28};
    const string views="840X40l50a=0i823828T38]0H40h20l20\\62j10m10860<20M02k10;11C@2Pm0863L20l00_02H02g021`1X=0L60l628034P31`31h1l50H>20m0c00W@20l30l38<2A<3i<2I<2A<2AL31L32@0BH2B832H32H2C832h3W`0R:0PD2P^0@620R30`30>3J:3H>3e@20n30n3a<26018010830>38>36b2@<3022<000B0@?0>S11l27`00V10>3J:3d22VB0>20Qi0";
    int Side(Box b,int width,int height){
        if(width<10||height<7||width>Max(60,h/5)||width*4<height*3||width>height*3||b.n*4<width*height||b.n*10>width*height*9)return 0;
        int valid=0,best=0,gray=0;
        for(int j=0;j<7;j++){
            int row=0,face=0,mirror=0;
            for(int i=0;i<7;i++){
                int p=At(b.x1+(2*i+3)*width/18,b.y1+(2*j+3)*height/18);
                int r=Red(p),g=Green(p),blue=Blue(p);
                if(g<119)row|=1<<i;
                if(g<119||g>=132&&g<207)valid++;
                if(Max(r,Max(g,blue))-Min(r,Min(g,blue))<=38)gray+=g<36?-6:1;
                int value=g<135?1:g>=192?128:0;
                face|=value<<i;mirror|=value<<(6-i);
            }
            cells[j]=row;cells[7+j]=face;cells[14+j]=mirror;
        }
        if(top&&gray>=36&&width>=13&&height>=11&&width<=height*2){
            for(int k=0;k<91;k+=7)for(int m=7;m<=14;m+=7){
                int d=0;
                for(int j=0;j<7&&d<17;j++){int u=3*(k+j);d+=Dist((Pair(views,u)+(views[u+2]-48)*4096)^cells[m+j]);}
                if(d<=13)return 150;
                if(d<=16)best=34;
            }
        }
        if(valid>=32&&width>=height)for(int k=0;k<49;k+=7){
            int d=0;
            for(int j=0;j<7;j++)d+=Dist(angles[k+j]^cells[j]);
            best=Max(best,valid-d*2);
        }
        return best<31?0:best>=35?147:137;
    }
    Ring Other(int kind){
        bool broad=kind==3||kind==5||kind==6;
        int bit=kind==7?262144:kind==6?131072:kind==5?512:kind==4?256:broad?128:kind==1?8:16,bestRank=-1000000;
        if(kind==4||kind==7)kind=2;
        if(broad)kind=1;
        Ring best=new Ring();
        for(int i=0;i<w*h;i+=2){
            if((mask[i]&bit)==0)continue;
            Box b=Flood(i,w,h,bit);
            int bw=b.x2-b.x1+1,bh=b.y2-b.y1+1;
            int x=(b.x1+b.x2)/2,y=(b.y1+b.y2)/2,rx=bw/2,ry=bh/2;
            if(!OnField(x,y))continue;
            int quality;
            if(kind==1){
                if(bw<Max(14,h/32)||bh<8||bw*10<bh*8||bh*10<bw*3||b.n*100<bw*bh*23||b.n*100>bw*bh*93||bw>w*9/10||bh>h*9/10)continue;
                if(x-rx<0||y-ry<0||x+rx>=w||y+ry>=h)continue;
                quality=Ordinary(x,y,rx,ry,broad);
                if(!top)y-=Min(ry/8,Max(0,rx-ry)*ry*2/h);
            }else if(bit==262144){
                if(y<h/6||y>h*84/100||x<w/30||x>w-w/35)continue;
                quality=Side(b,bw,bh);
            }else{
                /* Reject the HUD, hotbar and most menu icons. */
                if(y<h*15/100||y>h*89/100||x<w/24||x>w*23/24||Profile(b)==0)continue;
                quality=Max(Runner(0),Runner(1));
                if(trained)quality=Max(quality,Compare());

                if(!trained&&(bw<Max(6,h/88)||bh<Max(5,h/102)||quality<(bw<8||bh<6?132:124)||y>h*84/100))continue;
            }
            if(quality==0)continue;
            int dx=Abs(x-w/2),dy=Abs(y-h/2);
            int rank=quality*2-Max(dx,dy)-Min(dx,dy)/2;
            if(prev.score!=0&&prev.kind==kind&&Abs(x-prev.x)<Max(12,prev.rx)&&Abs(y-prev.y)<Max(12,prev.ry))rank+=waiting?390:65;
            if(rank<=bestRank)continue;
            bestRank=rank;best.kind=kind;best.score=quality;
            best.x=x;best.y=y;best.rx=rx;best.ry=ry;
        }
        return best;
    }
    Ring Combo(){
        int size=w*h,n1=0,n2=0,n4=0;
        int strong=0,pure=0,sun=0;
        disks=whites=glow=neutral=vivid=0;
        for(int i=0;i<size;i++){
            int p=pix[i],g=(p>>8)&255,r=(p>>16)&255,b=p&255;
            int k=0;
            if(g>=148){
                if(r>=60&&g-r>=15&&g-b>=22&&r+60>=b&&r*100>=g*32){
                    n4++;k=4;
                    if(g>=163){n2++;k=6;}
                    if(g>=204&&r>=75&&r*100>=g*36){n1++;k=7;}
                }
                if(!onlyCombo){
                    if(g>=170&&r*100<=g*32&&b*100<=g*39&&Abs(r-b)<=49){disks++;k|=8;}
                    if(Soft(r,g,b)){glow++;k|=128;if(g>=239&&g-r>=69&&g-b>=59)k|=131072;if(g>=218&&g-r>=89&&g-b>=77){k|=512;vivid++;if(g>=221&&g-r>=112&&g-b>=118)k|=524288;}}
                }
            }
            if(!onlyCombo&&g>=104&&Abs(r-g)<30&&Abs(b-g)<30&&Abs(b-r)<30)k|=262144;
            if(!onlyCombo&&g>=118&&r>=106&&b>=103&&Abs(r-g)<=32&&Abs(g-b)<=32&&Abs(r-b)<=36){
                whites++;k|=16;
                if(Abs(r-g)<=8&&Abs(g-b)<=8&&Abs(r-b)<=8){neutral++;k|=256;}
            }
            if(Sun(r,g,b)){k|=32768;sun++;}
            if(g>=224&&r>=95&&g-r>=28&&g-b>=36&&r-b>=12){k|=8192;pure++;}
            if(g>=191&&r>=75&&r*100>=g*34&&g-r>=12&&g-b>=19&&r+55>=b){k|=32;strong++;}
            if(!onlyCombo&&g>=32&&g<=185&&Abs(r-g)<=28&&Abs(g-b)<=28&&Abs(r-b)<=28){
                int shade=(r+g*2+b)/4;
                if(shade>=40&&shade<=90)k|=1024;
                if(shade>=40&&shade<=104)k|=16384;
                if(shade>=70&&shade<=169)k|=2048;
            }
            if(g>=144&&g<=195&&b>=g-8&&b<=g+20&&r<=g+5&&r>=g-32)k|=65536;
            mask[i]=k;
        }
        Ring best=new Ring();
        int rank=0;
        for(int pass=-1;pass<=3;pass++){
            int bit=pass<0?32768:pass==0?8192:1<<(pass-1);
            int count=pass<0?sun:pass==0?pure:bit==1?n1:bit==2?n2:n4;
            if(pass<0&&sun<130)continue;
            if(pass==0&&(count<280||pure==n1))continue;
            if(count<30||(bit==2&&n2==n1)||(bit==4&&(n4==n2||n4>size*3/4)))continue;
            for(int i=0;i<size;i+=3){
                if((mask[i]&bit)==0)continue;
                Box box=Flood(i,w,h,bit);
                int bw=box.x2-box.x1+1,bh=box.y2-box.y1+1;
                if(bw<16||bh<9||bw*10<bh*8||bh*10<bw*3||box.n*100<bw*bh*15||bw>w*9/10||bh>h*9/10)continue;
                if(pass<0&&(box.y2<h/6))continue;
                Ring t=Fit((box.x1+box.x2)/2,(box.y1+box.y2)/2,bw/2,bh/2,pass==0?1:bit);
                if(t.score==0||(pass==0&&t.score<112))continue;
                if(top&&bw!=bh){
                    int n=box.n,u=n*(1+t.x),v=n*(1+t.y);
                    for(int j=0;j<n;j++){u+=queue[j]%w;v+=queue[j]/w;}
                    t.x=u/(2*n);t.y=v/(2*n);
                }
                int value=t.score+(t.blue?9:0);
                if(prev.kind==0&&prev.score!=0&&Abs(t.x-prev.x)<prev.rx&&Abs(t.y-prev.y)<prev.ry)value+=waiting?190:centered?4:36;
                if(value>rank){best=t;rank=value;}
            }
            if(best.score>=114||(bit==2&&best.score>0))break;
        }
        if(best.score<135){
            for(int i=w*(h/10);i<size-w*(h/7);i+=3){
                if((mask[i]&65536)==0)continue;
                Box z=Flood(i,w,h,65536);
                int d=z.x2-z.x1+1,bh=z.y2-z.y1+1;
                if(d<3||d>h/9||Abs(bh-d)>Max(1,d/3)||z.n*10<bh*d*3||z.n*10>bh*d*8)continue;
                int x=(z.x1+z.x2)/2,y=(z.y1+z.y2)/2;
                if(x>w*4/5&&d<=Max(3,h/64)||!Inside(x-2*d,y-2*d)||!Inside(x+3*d,y+2*d)||x<w/27||x>w*26/27||y<h/8||x<w*31/100&&y<h/4)continue;
                int shell=0,milk=0,dark=0,digit=0,crescent=0,wood=0,baseSize=d*d;
                for(int l=-d;l<=0;l++)for(int k=Max(l+d/2,0);k<=d;k++){
                    int p=At(x+l,y+k),r=Red(p),g=Green(p),b=Blue(p);
                    if((k-l)*10>=d*8&&(k-l)*10<=d*13&&r-g>18&&r-g<60&&g-b>=7&&g-b<=42&&r<163&&r>=64)wood++;
                    if(r-g>15&&r-g<62&&g-b>=4&&g-b<=49&&r<176&&r>=60)shell++;
                }
                if(shell*100<26*baseSize||wood*100<11*baseSize)continue;
                for(int l=-d;l<=3*d;l++)for(int k=-d;k<=d;k++){
                    int p=At(x+l,y+k),r=Red(p),g=Green(p),b=Blue(p);
                    if(l*100<65*d){
                        if(k>l&&Abs(k+l)<=d*7/10&&k-l>=d*3/10&&k-l<=d*8/10&&r>177&&g>180&&b>165)crescent++;
                        if(r>169&&g>180&&b>166&&k*10>-8*d)milk++;
                    }else{
                        if(g<90&&r<89&&b<86)dark++;
                        if(g>199&&r>160&&b>155||g>172&&g>r+66&&g>b+68)digit++;
                    }
                }
                if(crescent*100<4*baseSize||milk*100<18*baseSize||dark*100<15*baseSize||digit*100<36*baseSize)continue;
                int hint=0;
                for(int l=Max(0,y-d*4);l<Min(h,y+d*6);l+=2)for(int m=Max(0,x-5*d);m<Min(w,x+7*d);m+=2){
                    int p=At(m,l);
                    if(Sun(Red(p),Green(p),Blue(p)))hint++;
                }
                if(hint<baseSize||d<h/72&&hint<baseSize*2)continue;
                best.hot=true;best.x=x+d*13/10;best.y=y+(top?d/2:d*15/10);best.rx=d*6;best.ry=d*4;
                best.score=d>=5&&shell*100>=30*baseSize&&dark*100>=20*baseSize?147:134;
                return best;
            }
        }
        if(best.score==0&&strong>=30){
            /* Separate the rim from other bright patches linked by narrow bridges. */
            for(int i=w+1;i<size-w-1;i++){
                if((mask[i]&mask[i-1]&mask[i+1]&mask[i-w]&mask[i+w]&32)!=0)mask[i]|=64;
            }
            for(int i=w+1;i<size-w-1;i+=2){
                if((mask[i]&64)==0)continue;
                Box box=Flood(i,w,h,64);
                int bw=box.x2-box.x1+3,bh=box.y2-box.y1+3;
                if(bw<14||bh<9||bw*10<bh*8||bh*10<bw*3||box.n*100<bw*bh*9||bw>w*9/10||bh>h*9/10)continue;
                int x=(box.x1+box.x2)/2,y=(box.y1+box.y2)/2;
                if(!Inside(x-bw/2,y-bh/2)||!Inside(x+bw/2,y+bh/2))continue;
                Ring hit=Fit(x,y,bw/2,bh/2,2);
                if(hit.score>best.score)best=hit;
            }
        }
        return best;
    }
    Ring prev;
    int streak,signX,signY,speedX,speedY;
    long last,started,travel,deadline;
    bool centered,blocked,done,timed,top;
    int Precision(int r){return Max(2,Min(5,r/12));}
    int Axis(int d,int radius,int velocity,int prior){
        int threshold=top?Precision(radius):Max(2,radius*(prior!=0?10:17)/100);
        if(Abs(d)<=threshold)return 0;
        int dir=d>0?1:-1;
        if(dir*velocity<0&&Abs(d)<=threshold+Min(top?radius/6:radius*42/100,Abs(velocity)))return 0;
        return dir;
    }
    void ResetTrack(){
        prev=new Ring();
        streak=signX=signY=speedX=speedY=0;
        blocked=centered=false;
    }
    int Drive(Ring t,long ms,int ax,int ay){
        if(deadline>0&&ms>=deadline)done=true;
        if(done)return 0;
        if(t.score==0||(t.kind!=0&&prev.kind==0&&prev.score>0&&ms-last<80)){
            if(ms-last>90)ResetTrack();
            signX=signY=0;centered=false;
            return 0;
        }
        int dx=t.x-prev.x,dy=t.y-prev.y;
        long dt=ms-last;
        int gap=Max(t.kind==2?24:12,h/(streak>=2?8:14));
        if(prev.kind!=t.kind||prev.score==0||dt>235||t.kind==2&&dt>75&&t.score<142&&Abs(dx)+Abs(dy)>Max(12,t.rx)||Abs(dx)>Max(gap,t.rx)||Abs(dy)>Max(gap,t.ry)||Abs(prev.rx-t.rx)>Max(6,t.rx/2)){
            ResetTrack();
            started=travel=ms;
        }else if(dt>0){
            speedX=(speedX*2+dx*38/(int)dt)/3;speedY=(speedY*2+dy*38/(int)dt)/3;
            if(Abs(dx)+Abs(dy)>1){travel=ms;if(blocked&&ms-started<2850)blocked=false;}
        }
        last=ms;prev=t;streak++;
        if(t.kind==0&&timed&&deadline==0&&streak>=2)deadline=started+57500;
        int ex=t.x-ax,ey=t.y-ay;
        int rx=t.kind==2?Max(24,t.rx*2):t.rx,ry=t.kind==2?Max(24,t.ry*2):t.ry;
        bool tilted=t.hot&&!top&&ry*10<rx*9;
        int band=tilted?(centered?56:streak>=2&&ms-travel>=60?51:28):t.kind==2?17:centered?29:19;
        int height=tilted?Max(32,band):band;
        centered=t.packed?Abs(ex)<=rx/4&&Abs(ey)<=ry/4:top&&t.kind!=2?Abs(ex)<=Precision(rx)&&Abs(ey)<=Precision(ry):Abs(ex)<=Max(3,rx*band/100)&&Abs(ey)<=Max(3,ry*height/100);
        if(centered)travel=ms;
        if(!centered&&(ms-started>2850||ms-travel>450))blocked=true;
        if(blocked||centered||(streak<2&&t.score<(t.kind==0?130:142)))return 0;
        signX=Axis(ex,rx,speedX,signX);signY=Axis(ey,ry,speedY,signY);
        return (signX<0?1:signX>0?2:0)|(signY<0?4:signY>0?8:0);
    }
    /* Stay where the last target landed and watch for the next one. */
    long holdUntil,comboUntil,landedUntil;
    int landedKind,brake;

    bool homeSet,field;
    int failures;
    int lx,ly,hx,hy,patches;

    int[] countX=new int[160];
    int[] countY=new int[80];

    void Observe(){
        patches=0;int s=Max(7,h/42),nx=Min(159,w/s),ny=Min(79,h/s);
        for(int i=0;i<nx;i++)countX[i]=0;
        for(int i=0;i<ny;i++)countY[i]=0;
        for(int j=ny/7;j<ny*9/10;j++)for(int i=1;i<nx-1;i++){
            int grass=0,light=0;
            for(int y=0;y<4;y++)for(int x=0;x<4;x++){
                int p=At(i*s+x*s/4,j*s+y*s/4),r=Red(p),g=Green(p),b=Blue(p);
                if(g>=101&&g-r>=16&&g-b>=14&&b>=26&&r>=27&&Abs(r-b)<73)grass++;
                if(g>=150&&r>=143&&b>=137&&Abs(r-b)<61&&Abs(r-g)<54||r>174&&g<112&&b<108||b>166&&b>r+66&&b>g+57)light++;
            }

            if(grass>=8)patches++;
            if(grass>=2&&light>=1){
                countY[j]++;patches++;
                if(j>=ny*4/10&&j<=ny*7/10)countX[i]++;
            }
        }
        lx=w;hx=0;ly=h;hy=0;
        for(int i=1;i<nx-1;i++)if(countX[i]>=2&&countX[i-1]+countX[i+1]>=3){
            lx=Min(lx,i*s);hx=(i+1)*s;
        }
        for(int i=1;i<ny-1;i++)if(countY[i]>=Max(3,nx/12)&&countY[i-1]+countY[i+1]>=nx/7){
            ly=Min(ly,i*s);hy=(i+1)*s;
        }
        field=hx-lx>Max(w/8,h/6)&&hy-ly>h/9&&lx<w*6/10&&hx>w*4/10&&ly<h*3/5&&hy>h*2/5;
        failures=field?0:failures+1;
    }
    /* Estimate local perspective using the ratio of horizontal and vertical
       grass-to-flower transitions in a strip across the avatar. */
    bool Lawn(int p){
        int g=Green(p);
        return g>95&&g>Red(p)+15&&g>Blue(p)+13;
    }
    int ViewRatio(){
        if(!field)return 0;
        int u=0,v=0;
        for(int y=h*38/100;y<h*62/100;y++)for(int x=w/15;x<w-w/15;x++){
            int i=y*w+x,p=pix[i],r=Red(p),g=Green(p),b=Blue(p);
            if(r>140&&r*10>g*16&&r*10>b*15||r>161&&b>150&&g>171&&g+12>r){
                if(Lawn(pix[i-2]))u++;
                if(Lawn(pix[i-w*2]))v++;
            }
        }
        return v>h?u*100/v:0;
    }
    void Home(){
        if(!field)return;

        ClearWait();homeSet=true;brake=0;landedUntil=holdUntil=comboUntil=0;
        ResetTrack();
    }
    int Guard(int keys,int ax,int ay){
        if(assist)return keys;
        int mx=Max(h/23,(hx-lx)/22),my=Max(h/24,(hy-ly)/17);
        if(ax-lx<=mx)keys&=14;
        if(hx-ax<=mx)keys&=13;
        if(ay-ly<=my)keys&=11;
        if(hy-ay<=my)keys&=7;
        return field?keys:0;
    }
    bool waiting,stayHere;
    bool Sky(){
        int n=0,c=0;
        for(int i=w*(h/8);i<w*(h/4);i+=113){
            int p=pix[i];n++;
            if(Blue(p)>=220&&Blue(p)-Red(p)>=38&&Green(p)>171&&Blue(p)>Green(p)+5)c++;
        }
        return c*8>n;
    }
    Ring stale;
    long omit;
    bool Ignore(Ring t,long ms){
        if(t.score==0)return false;
        if(ms<omit&&t.kind==stale.kind&&Abs(stale.x-t.x)+Abs(stale.y-t.y)<Max(8,h/40))return true;
        if(prev.kind!=t.kind||prev.score==0||Abs(t.x-prev.x)+Abs(t.y-prev.y)>Max(6,h/46))return false;
        if(!blocked&&!(t.kind==2&&centered&&ms-started>230))return false;
        stale=t;omit=ms+430;
        ResetTrack();holdUntil=landedUntil=comboUntil=0;
        return true;
    }
    int focusX,focusY;
    long gone;
    Ring spot;
    void ClearWait(){
        waiting=false;gone=0;focusX=-w;
    }
    int Rest(Ring t,long ms,int ax,int ay){
        if(!waiting)return -1;
        bool fruit=t.score>0&&t.kind<2;
        if(fruit&&Abs(t.x-ax)<=Max(5,t.rx*(t.hot||t.packed?56:39)/100)&&Abs(t.y-ay)<=Max(4,(t.packed?Max(t.rx,t.ry):t.ry)*(t.hot||t.packed?56:39)/100)){
            gone=0;spot=t;focusX=-w;return 0;
        }
        if(gone==0){gone=ms;focusX=-w;}
        bool next=fruit&&Abs(t.x-focusX)+Abs(t.y-focusY)<=Max(10,t.rx/2);
        focusX=fruit?t.x:-w;focusY=t.y;
        if((!next||spot.kind==0&&t.kind>0)&&ms-gone<(spot.packed?180:112))return 0;
        ClearWait();ResetTrack();landedUntil=holdUntil=comboUntil=0;
        return -1;
    }
    int pace;
    int Navigate(Ring t,long ms,int ax,int ay,int pressed){
        int prior=brake;brake=0;
        if(timed&&deadline>0&&ms>=deadline){done=true;return 0;}
        if(!assist&&(!homeSet||!field))return 0;
        int fx=calibrated?footX:w/2,fy=top?ay:calibrated?footY:h/2+h/20;
        if((t.kind!=0||t.score<128)&&!OnField(t.x,t.y))t=new Ring();
        bool combo=t.score>0&&t.kind==0;
        if(ms<landedUntil&&(t.score==0||t.kind>landedKind))return 0;
        if(pressed!=0&&!blocked&&!centered&&prev.score>0&&(streak>=2||prev.score>=142)&&(t.score==0||t.kind>prev.kind)){
            int age=(int)(ms-last);
            if(age>=0&&age<=(prev.kind==2?top?205:145:108)){
                int bx=Abs(prev.x-ax),by=Abs(prev.y-ay);
                int margin=top?Max(4,Max(prev.kind==2?68:32,pace)*(age+5)/100):Max(h/16+h*Max(0,age-16)/510,Max(Abs(speedX),Abs(speedY))*(age+25)/38+8);
                int keep=Guard(pressed,fx,fy);
                if(bx<=margin)keep&=12;
                if(by<=margin)keep&=3;
                if(keep!=0){
                    int remain=Max(bx,by)*100/Max(45,pace)-age;
                    if(top&&remain<75)brake=Max(7,remain);
                    return keep;
                }
            }
        }
        if(combo)comboUntil=ms+104;
        if(!combo&&ms<comboUntil)return 0;
        int frame=Min(85,Max(1,(int)(ms-last)));
        int ddx=Abs(t.x-prev.x),ddy=Abs(t.y-prev.y);
        int movement=Drive(t,ms,ax,ay);
        if(done)return 0;
        if(t.score!=0&&centered&&(streak>1||t.score>=(combo?130:142))){
            landedKind=t.kind;
            if(t.kind!=2){waiting=true;spot=t;gone=0;brake=0;}
            landedUntil=holdUntil=ms+(combo?170:t.kind==1?105:45);
            return 0;
        }
        if(t.score!=0&&!blocked){
            holdUntil=ms+(combo?100:t.kind==2?205:90);
            int keys=Guard(movement,fx,fy);
            if(keys==0)return 0;
            int ex=Abs(t.x-ax),ey=Abs(t.y-ay);
            if(t.kind!=2){
                if(ex>ey*4&&ey<t.ry/2)keys&=3;
                if(ey>ex*4&&ex<t.rx/2)keys&=12;
            }
            int d=Max((keys&3)!=0?ex:0,(keys&12)!=0?ey:0);
            if(streak>1&&prior>0&&prior<=frame+10&&d<=Max(h/19,Min(55,frame)*Max(56,pace)/90))return 0;
            int moved=Max(ddx,ddy);
            if(streak<2)pace=0;
            else if(moved>1&&moved<h/5)pace=Min(250,moved*100/frame);
            int time=d*90/Max(58,pace);
            if(d<h/4&&time<frame+8)brake=Max(5,time);
            if(d<h/9&&pace==0&&d<=frame+10)brake=Max(5,d*4/5);

            return keys;
        }
        if(ms<holdUntil)return 0;
        ResetTrack();
        return 0;
    }
    int reads,zoom;
    bool undo,assist;
    long unmarked;int originX,originY;
    bool Confirm(Ring t,long now){
        assist=false;
        if(field){unmarked=0;return true;}
        if(t.score==0||t.kind==2||t.kind==1&&patches<24){
            if(now-last>180)unmarked=0;
            ResetTrack();return false;
        }
        if(unmarked==0||Abs(t.x-originX)+Abs(t.y-originY)>h/3){unmarked=now;originX=t.x;originY=t.y;}
        if(t.score<130||now-unmarked>580||t.y<h/7||t.y>h*86/100||t.x<w/20||t.x>w*19/20){
            ResetTrack();return false;
        }
        if(prev.kind!=t.kind||prev.score<130||now-last>110||Abs(t.x-prev.x)+Abs(t.y-prev.y)>Max(h/9,t.rx)){
            ResetTrack();prev=t;started=travel=last=now;return false;
        }
        assist=true;return true;
    }
    bool Fits(){
        int m=Max(7,h/42);
        return field&&lx>=m*3&&hx<=w-m*4&&ly>=h/5&&hy<=h*82/100;
    }
    int Seek(){
        if(homeSet||!field||++reads<2)return 0;
        if((zoom==0||undo)&&zoom<2&&hx-lx<w*32/100&&hy-ly<h*39/100){undo=true;zoom++;return -1;}
        if(!undo&&zoom<3&&!Fits()){zoom++;return -1;}
        Home();return 0;
    }
    /* Standard Windows */
    /* Standard Windows screen, focus and keyboard functions. */
    const string U="user32.dll", G="gdi32.dll", K="kernel32.dll";
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int left,top,right,bottom; }
    [StructLayout(LayoutKind.Sequential)] struct Point { public int x,y; }
    [DllImport(U)] static extern IntPtr GetForegroundWindow();
    [DllImport(U)] static extern int GetWindowThreadProcessId(IntPtr window,out int pid);
    [DllImport(U)] static extern bool IsIconic(IntPtr window);
    [DllImport(U)] static extern bool GetClientRect(IntPtr window,out Rect bounds);
    [DllImport(U)] static extern bool ClientToScreen(IntPtr window,ref Point corner);
    [DllImport(U)] static extern bool GetCursorPos(out Point point);
    [DllImport(U)] static extern bool SetCursorPos(int x,int y);
    [DllImport(U)] static extern IntPtr WindowFromPoint(Point pt);
    [DllImport(U)] static extern bool IsChild(IntPtr parent,IntPtr window);
    [DllImport(U)] static extern short GetAsyncKeyState(int key);
    [DllImport(U)] static extern uint SendInput(uint count,[In] byte[] input,int size);
    [DllImport(U)] static extern IntPtr GetDC(IntPtr window);
    [DllImport(U)] static extern int ReleaseDC(IntPtr window,IntPtr dc);
    [DllImport(U)] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport(K)] static extern IntPtr OpenProcess(int access,bool inherit,int pid);
    [DllImport(K,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern bool QueryFullProcessImageNameW(IntPtr proc,int flags,System.Text.StringBuilder path,ref int length);
    [DllImport(K)] static extern bool CloseHandle(IntPtr handle);
    [DllImport(K)] static extern long GetTickCount64();
    [DllImport(G)] static extern IntPtr CreateCompatibleDC(IntPtr source);
    [DllImport(G)] static extern IntPtr CreateDIBSection(IntPtr dc,[In] int[] info,int use,out IntPtr bits,IntPtr section,int offset);
    [DllImport(G)] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport(G)] static extern int SetStretchBltMode(IntPtr dc,int mode);
    [DllImport(G)] static extern bool StretchBlt(IntPtr target,int x,int y,int width,int height,IntPtr source,int sx,int sy,int sw,int sh,int mode);
    [DllImport(G)] static extern bool GdiFlush();
    [DllImport(G)] static extern bool DeleteObject(IntPtr handle);
    [DllImport(G)] static extern bool DeleteDC(IntPtr dc);
    [DllImport("winmm.dll")] static extern int timeBeginPeriod(int period);
    [DllImport("winmm.dll")] static extern int timeEndPeriod(int period);
    IntPtr game,screen,dc,bitmap,old,bits,dpi;
    [DllImport(U,CharSet=CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex,string cls,string text,uint style,int x,int y,int width,int height,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr param);
    [DllImport(U,CharSet=CharSet.Unicode)] static extern bool SetWindowText(IntPtr window,string text);
    [DllImport(U)] static extern bool DestroyWindow(IntPtr window);
    IntPtr hud;
    long nextStatus;
    void Status(Point pt,Ring target,long now,long spent){
        if(now<nextStatus)return;
        nextStatus=now+80;
        IntPtr nil=IntPtr.Zero;
        if(hud==nil)hud=CreateWindowEx(0x080000A8,"STATIC","",0x90000201,pt.x+sw-304,pt.y+2,300,21,nil,nil,nil,nil);
        if(hud==nil)return;
        string label=target.score==0?"SZUKAM":target.kind==0?"COMBO":target.kind==1?"KOKOS":"HASTE";
        string mode=dragging?(top?"360":"OBROT"):preview?"PODGLAD":spent>205?"WOLNO":waiting?"CZEKAM":held!=0?"BIEG":blocked?"BLOKADA":centered?"CEL":stayHere?"KAMERA OFF":"STOP";
        SetWindowText(hud,(field?(sample!=0?"KOLOR":"POLE"):"BRAK POLA")+" | "+label+" | "+mode+" | "+spent+" ms");
        System.Windows.Forms.Application.DoEvents();
    }
    int sw,sh,held;
    int[] codes={30,32,17,31};
    byte[] input=new byte[IntPtr.Size==8?40:28];
    bool[] prior=new bool[256];
    bool highResolution,preview;
    bool IsGame(IntPtr window){
        if(window==IntPtr.Zero||IsIconic(window))return false;
        int pid;
        if(GetWindowThreadProcessId(window,out pid)==0)return false;
        IntPtr proc=OpenProcess(4096,false,pid);
        if(proc==IntPtr.Zero)return false;
        try{
            int n=2048;
            System.Text.StringBuilder path=new System.Text.StringBuilder(n);
            if(!QueryFullProcessImageNameW(proc,0,path,ref n))return false;
            string name=System.IO.Path.GetFileName(path.ToString()).ToLowerInvariant();
            return name=="robloxplayerbeta.exe"||name=="robloxplayer.exe"||name=="windows10universal.exe";
        }finally{CloseHandle(proc);}
    }
    bool Down(int key){return GetAsyncKeyState(key)<0;}
    bool Tap(int key){
        bool active=Down(key),first=active&&!prior[key];
        prior[key]=active;return first;
    }
    bool Cancel(){return Down(27)||Down(121);}
    bool Busy(){return Down(9)||Down(13)||Down(17)||Down(18)||Down(91)||Down(92)||Down(191);}
    bool Safe(){return GetForegroundWindow()==game&&!IsIconic(game)&&!Cancel()&&!Busy();}
    bool SendKeysForMove(int want){
        int offset=IntPtr.Size;
        input[0]=1;
        for(int down=0;down<2;down++)for(int i=0;i<4;i++){
            int flag=1<<i;
            if(((held^want)&flag)==0||((want&flag)!=0)!=(down==1))continue;
            if(down==1&&!Safe())return false;
            input[offset+2]=(byte)codes[i];
            input[offset+4]=(byte)(down==1?8:10);
            if(SendInput(1,input,input.Length)!=1)return false;
            held^=flag;
        }
        return true;
    }
    void Release(){
        lock(input)for(int i=0;i<4&&held!=0;i++)if(!SendKeysForMove(0))Thread.Sleep(1);
    }
    void Setup(){
        Rect r;
        if(!GetClientRect(game,out r)||r.right<320||r.bottom<200||r.right>16384||r.bottom>16384)throw new Exception("Powieksz okno gry.");
        sw=r.right;sh=r.bottom;
        w=Min(960,sw);h=sh*w/sw;
        if(h>600){w=sw*600/sh;h=600;}
        if(w<128||h<96)throw new Exception("Zmien proporcje okna gry.");
        pix=new int[w*h];queue=new int[w*h];mask=new int[w*h];
        int[] info=new int[10];
        info[0]=40;info[1]=w;info[2]=-h;info[3]=2097153;
        screen=GetDC(IntPtr.Zero);
        if(screen==IntPtr.Zero)throw new Exception("Brak obrazu ekranu.");
        dc=CreateCompatibleDC(screen);
        if(dc==IntPtr.Zero)throw new Exception("Blad odczytu ekranu.");
        bitmap=CreateDIBSection(screen,info,0,out bits,IntPtr.Zero,0);
        if(bitmap==IntPtr.Zero||bits==IntPtr.Zero)throw new Exception("Brak bufora obrazu.");
        old=SelectObject(dc,bitmap);
        if(old==IntPtr.Zero||SetStretchBltMode(dc,3)==0)throw new Exception("Blad bufora obrazu.");
        highResolution=timeBeginPeriod(1)==0;
    }
    byte[] mouse=new byte[IntPtr.Size==8?40:28];
    bool digging,digOff,moved;
    long nextDig;
    bool Left(bool down){
        mouse[IntPtr.Size+12]=(byte)(down?2:4);
        if(SendInput(1,mouse,mouse.Length)!=1)return false;
        digging=down;
        return true;
    }
    void Lift(){
        for(int i=0;i<4&&digging;i++)if(!Left(false))Thread.Sleep(1);
    }
    void AllUp(){
        UpOne();Lift();Release();StopPan();
    }
    void Dig(Point corner,long now){
        if(digOff||preview||!Safe()){Lift();return;}
        if(!moved){
            if(Down(1)||Down(2)||now<nextDig)return;
            if(!SetCursorPos(corner.x+sw/2,corner.y+sh/2))return;
            moved=true;nextDig=now+25;return;
        }
        Point pt;
        if(!GetCursorPos(out pt)||Abs(pt.x-corner.x-sw/2)>sw/4||Abs(pt.y-corner.y-sh/2)>sh/4){
            Lift();return;
        }
        IntPtr hit=WindowFromPoint(pt);
        if(hit!=game&&!IsChild(game,hit)){Lift();return;}
        if(digging){
            if(now>=nextDig){Lift();nextDig=now+48;}
            return;
        }
        if(!Down(1)&&!Down(2)&&now>=nextDig&&Safe()){
            nextDig=now+98;
            Left(true);
        }
    }
    bool oneHeld,placed;
    bool One(bool press){
        if(press&&!Safe())return false;
        int k=IntPtr.Size;
        input[0]=1;input[k+2]=2;input[k+4]=(byte)(press?8:10);
        if(SendInput(1,input,input.Length)!=1)return false;
        oneHeld=press;return true;
    }
    void UpOne(){
        for(int i=0;i<4&&oneHeld;i++)if(!One(false))Thread.Sleep(1);
    }
    void Close(){
        if(watch!=null)watch.Dispose();
        AllUp();
        if(hud!=IntPtr.Zero)DestroyWindow(hud);
        if(highResolution)timeEndPeriod(1);
        if(old!=IntPtr.Zero)SelectObject(dc,old);
        if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);
        if(dc!=IntPtr.Zero)DeleteDC(dc);
        if(screen!=IntPtr.Zero)ReleaseDC(IntPtr.Zero,screen);
        if(dpi!=IntPtr.Zero)SetThreadDpiAwarenessContext(dpi);
    }
    bool Ready(Point corner){
        if(!Safe()||Down(1)||Down(2)||!SetCursorPos(corner.x+sw/2,corner.y+sh/2))return false;
        Thread.Sleep(20);
        Point pt;
        if(!GetCursorPos(out pt))return false;
        IntPtr hit=WindowFromPoint(pt);
        return hit==game||IsChild(game,hit);
    }
    bool Zoom(Point corner){
        if(!Ready(corner))return false;
        byte[] wheel=new byte[mouse.Length];
        int i=IntPtr.Size+8;
        int delta=undo?120:-120;
        for(int j=0;j<4;j++)wheel[i+j]=(byte)((delta>>(8*j))&255);
        wheel[i+5]=8;
        return Safe()&&SendInput(1,wheel,wheel.Length)==1;
    }
    Timer watch;
    long sent;
    bool dragging;
    long motionAt,stopAt;
    byte[] dragBytes=new byte[IntPtr.Size==8?40:28];
    bool MouseTurn(int dx,int dy,int flag){
        if(flag!=16&&!Safe())return false;
        int k=IntPtr.Size;
        for(int i=0;i<4;i++)dragBytes[k+i]=(byte)((dx>>(8*i))&255);
        for(int i=0;i<4;i++)dragBytes[k+4+i]=(byte)((dy>>(8*i))&255);
        dragBytes[k+12]=(byte)flag;
        return SendInput(1,dragBytes,dragBytes.Length)==1;
    }
    void UpRight(){
        for(int i=0;i<4&&dragging;i++){
            if(MouseTurn(0,0,16))dragging=false;else Thread.Sleep(1);
        }
    }
    bool attempted;
    long nextPan,reframe;
    int yaw;bool adjusted,high;
    bool reverse;
    bool Scan(Point pt,long ms){
        if(!dragging){
            if(!attempted||stayHere||ms<nextPan||held!=0||waiting||failures>=110)return false;
            Lift();
            if(!Ready(pt))return false;

            lock(input){
                if(!MouseTurn(0,0,8))return false;
                dragging=true;motionAt=GetTickCount64();
            }
            return true;
        }
        lock(input){
            if(ms-motionAt<(top?20:24)){Thread.Sleep(2);return true;}
            if(!dragging)return false;
            if(top){
                if(!adjusted&&field){
                    adjusted=true;
                    int ratio=ViewRatio();
                    int dy=ratio>83?-Min(62,(ratio-77)*5):ratio>0&&ratio<62?38:0;
                    if(dy!=0&&MouseTurn(0,dy,1)){
                        motionAt=GetTickCount64();return true;
                    }
                }
                /* Stop periodically just long enough for an Auto Dig pulse. */
                if(yaw>=22){
                    yaw=0;UpRight();nextPan=ms+125;return true;
                }
                if(!MouseTurn(120,0,1)){UpRight();return false;}
                motionAt=GetTickCount64();yaw++;return true;
            }
            if(Abs(yaw)==3&&reverse==(yaw<0)){
                reverse=!reverse;UpRight();nextPan=ms+78;
                return true;
            }
            int direction=reverse?-1:1;
            if(!MouseTurn(direction*64,0,1)){UpRight();return false;}
            motionAt=GetTickCount64();yaw+=direction;
        }
        return true;
    }
    bool Above(Point corner){
        if(!Ready(corner))return false;
        lock(input){
            if(held!=0||dragging||!MouseTurn(0,0,8))return false;
            dragging=true;motionAt=GetTickCount64();
        }
        try{
            for(int i=0;i<9;i++){
                Thread.Sleep(21);
                lock(input){
                    if(!dragging||!MouseTurn(0,145,1))return false;
                    motionAt=GetTickCount64();
                }
            }
            Thread.Sleep(22);
            for(int j=0;j<(top&&!high?3:1);j++){
                lock(input){
                    if(!dragging||!MouseTurn(0,top?-104:-92,1))return false;
                    motionAt=GetTickCount64();
                }
                Thread.Sleep(23);
            }
        }finally{lock(input)UpRight();}
        return !dragging&&Safe();
    }
    void StopPan(){lock(input)UpRight();}
    void Check(object obj){
        lock(input){
            long now=GetTickCount64();
            if(held!=0&&(now-sent>98||now>=stopAt||!Safe()))Release();
            if(dragging&&(now-motionAt>100||!Safe()))UpRight();
        }
    }
    bool Step(int want,long spent){
        lock(input){
            if(!Safe()||want!=0&&(dragging)||!SendKeysForMove(want))return false;
            sent=GetTickCount64();stopAt=sent+(homeSet&&brake>0?brake:99);
        }

        return true;
    }
    void Run(){
        try{dpi=SetThreadDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){}
        long waitUntil=GetTickCount64()+30000;
        while(true){
            if(Cancel())return;
            game=GetForegroundWindow();
            if(IsGame(game)&&!Busy()&&!Down(65)&&!Down(68)&&!Down(87)&&!Down(83))break;
            if(GetTickCount64()>=waitUntil)return;
            Thread.Sleep(20);
        }
        top=true;Setup();
        watch=new Timer(Check,null,5,5);
        int black=0;
        int sampling=0;
        nextDig=GetTickCount64()+160;
        while(Safe()){
            long start=GetTickCount64();
            if(deadline>0&&start>=deadline)return;
            Rect r;
            Point corner=new Point();
            if(!GetClientRect(game,out r)||r.right!=sw||r.bottom!=sh||!ClientToScreen(game,ref corner))return;
            if(Tap(36)){StopPan();stayHere=!stayHere;nextStatus=0;}
            if(Tap(113)){StopPan();digOff=!digOff;Lift();moved=false;nextDig=start+80;}
            if(Tap(118)){
                AllUp();preview=!preview;moved=false;
                ClearWait();ResetTrack();deadline=holdUntil=comboUntil=0;timed=false;
            }
            if(Tap(119)&&!preview&&deadline==0){timed=true;ResetTrack();}
            if(Tap(115)){AllUp();onlyCombo=!onlyCombo;ResetTrack();}
            if(Tap(116)){calibrated=false;trained=false;onlyCombo=false;sample=0;ResetTrack();}
            if(Tap(117)){
                Point pt;
                if(GetCursorPos(out pt)){
                    int x=pt.x-corner.x,y=pt.y-corner.y;
                    if(x>sw/5&&x<sw*4/5&&y>sh/4&&y<sh*4/5){
                        footX=x*w/sw;footY=y*h/sh;calibrated=true;
                        ResetTrack();
                    }
                }
            }
            if(Down(114)||Down(112)){
                AllUp();sampling=Down(114)?2:1;moved=false;ResetTrack();Thread.Sleep(10);continue;
            }
            if(!StretchBlt(dc,0,0,w,h,screen,corner.x,corner.y,sw,sh,black>0?1087111200:13369376)||!GdiFlush())return;
            Marshal.Copy(bits,pix,0,pix.Length);
            int lit=0;
            for(int j=0;j<pix.Length;j+=587)if((pix[j]&0xFFFFFF)>0){lit++;if(lit>=5)break;}
            if(lit<5){
                AllUp();ResetTrack();field=false;Status(corner,new Ring(),start,0);
                if(hud!=IntPtr.Zero)SetWindowText(hud,"BRAK OBRAZU - tryb okienkowy");
                if(++black>=320)return;
                Thread.Sleep(10);continue;
            }
            black=0;
            if(sampling!=0){
                onlyCombo=false;
                Point pt;
                if(GetCursorPos(out pt)){
                    int px=(pt.x-corner.x)*w/sw,py=(pt.y-corner.y)*h/sh;
                    if(sampling==2){Combo();Learn(px,py);}else Pick(px,py);
                }
                sampling=0;continue;
            }
            Observe();
            if(Tap(120)){AllUp();ClearWait();yaw=reads=zoom=0;adjusted=high=false;top=!top;attempted=undo=homeSet=calibrated=false;}
            if(!attempted&&!preview&&!homeSet){
                if(Down(1)||Down(2)){Thread.Sleep(16);continue;}
                AllUp();ResetTrack();
                int ratio=top&&!placed?ViewRatio():0;
                adjusted=ratio>=66&&ratio<=79;
                if(adjusted&&ly>=h/6&&hy<=h*84/100)zoom=11;
                attempted=adjusted||Above(corner);
                nextPan=GetTickCount64()+85;Thread.Sleep(45);continue;
            }
            Ring target=Find();
            if(top&&attempted&&!preview&&!stayHere&&target.score==0&&!waiting&&held==0&&start>=reframe&&!field&&(Sky()||failures==30)){
                AllUp();ClearWait();ResetTrack();
                high=adjusted=true;Above(corner);reframe=start+3500;yaw=0;
                Thread.Sleep(35);continue;
            }
            long now=GetTickCount64();
            if(!Safe())return;
            Status(corner,target,now,now-start);
            if(!Safe())return;
            if(now-start>205){AllUp();ResetTrack();continue;}
            if(preview){
                int cx=target.score>0?target.x:w/2,cy=target.score>0?target.y:h/2;
                SetCursorPos(corner.x+cx*sw/w,corner.y+cy*sh/h);
                Thread.Sleep(12);continue;
            }

            if(Ignore(target,now)){
                target=new Ring();nextPan=0;
            }
            if(dragging){
                if(target.score==0&&(!field||placed&&homeSet)&&Scan(corner,now))continue;
                StopPan();nextPan=now+74;
            }
            if(!Confirm(target,now)){
                if(failures==1){
                    AllUp();
                }else{Release();Lift();}
                reads=0;
                if(waiting&&gone==0)gone=now;
                if(waiting&&now-gone>126)ClearWait();
                if((homeSet||patches>=24)&&failures>2&&failures<110&&target.score==0&&Scan(corner,now))continue;
                Thread.Sleep(14);continue;
            }
            if(!homeSet&&!preview&&field){
                if(target.score>0&&target.kind<2||target.score>=130)Home();
                int key=Seek();
                if(key<0){
                    Release();
                    if(!Zoom(corner))Home();
                    Thread.Sleep(40);
                }else{
                    if(!Step(key,now-start))return;
                    Thread.Sleep(10);
                }
                continue;
            }
            if(!placed&&!preview&&field){
                if(Down(49)){Thread.Sleep(15);continue;}
                Home();
                if(!One(true))return;
                try{Thread.Sleep(54);}finally{UpOne();}
                if(oneHeld||!Safe())return;
                placed=true;
                continue;
            }
            int ax=calibrated?footX:w/2,ay=calibrated?footY:h/2+Max(0,target.rx-target.ry)*45/100;
            if(target.hot&&!calibrated)ay=h/2+Min(target.rx*35/100,Max(0,target.rx-target.ry)*2);
            if(top&&!calibrated)ay=h/2+h/120;
            if(target.kind==2&&!top)ay=calibrated?footY-target.ry:h/2+h/50;

            int want=Rest(target,now,ax,ay);
            if(!waiting&&target.score==0&&field&&!undo&&zoom<(top?11:4)&&!stayHere&&attempted&&held==0&&now>nextPan&&now>=holdUntil&&!Fits()){
                Lift();zoom++;if(Zoom(corner)){nextPan=now+(top?55:95);continue;}
            }
            if(want<0)want=Navigate(target,now,ax,ay,held);
            if(done)return;
            if(want==0&&!waiting&&target.score==0&&now>=holdUntil&&now>=comboUntil){
                if(Scan(corner,now))continue;
            }else if(target.score!=0)nextPan=now+58;
            if(dragging)StopPan();
            if(!Step(want,now-start))return;
            if(!dragging&&field)Dig(corner,now);
            int delay=Max(1,8-(int)(GetTickCount64()-start));
            if(deadline>0){
                int left=(int)(deadline-GetTickCount64());
                if(left<=0)return;
                delay=Min(delay,left);
            }
            Thread.Sleep(delay);
        }
    }
    public static void Main(){
        Program p=new Program();
        try{p.Run();}finally{p.Close();}
    }
}
