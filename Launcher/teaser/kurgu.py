# 90 sn teaser: kare klasörleri + kartlar + ses -> mp4.  kurgu.py ses | video | hepsi
import sys,os,subprocess,concurrent.futures as cf; sys.path.insert(0,'D:/Unity/Projects/_tools'); FPS=30
# (başlangıç, bitiş, klip, klipte başlangıç, solma giriş, solma çıkış, renk)
N='eq=gamma=1.28:contrast=1.12:saturation=1.12'; EDL=[(0,9.0,'kalp',0,.9,1.4,'eq=contrast=1.14:saturation=1.05'),(9.3,11.5,'*KALP SUSTU.',0,.5,.5,''),(11.6,16.1,'t_dehliz',1,.6,.35,'eq=gamma=1.12:contrast=1.18:saturation=0.95'),(16.1,21.0,'cikis',.5,.35,.6,'eq=gamma=0.98:contrast=1.16:saturation=0.95,colorbalance=rs=.05:bs=.08:rm=.04:bm=.03'),(21.1,23.0,'*UÇURUMDAN YALNIZCA BİRİ DÖNDÜ.',0,.45,.4,''),
 (23.1,27.3,'ates',0,.4,.25,N),(27.3,30.7,'cadi',.3,.2,.2,N),(30.7,35.9,'t_mezar',1.2,.25,.12,'eq=gamma=1.35:contrast=1.14:saturation=1'),(35.9,39.9,'t_idam',1,0,.12,N),(39.9,43.5,'t_ayna',2.2,0,0,N),(43.5,47.6,'t_kale',1.8,0,.12,'eq=gamma=1.4:contrast=1.14:saturation=1.1'),(47.6,51.5,'t_ayin',2.8,.1,.4,N),
 (51.6,53.8,'*ŞİMDİ HERKES ONU ARIYOR.',0,.4,.4,''),(53.9,59.6,'t_muhafiz',1.2,.5,0,'eq=gamma=1.3:contrast=1.15:saturation=1.15'),(59.6,63.4,'t_kahraman',.4,0,1,N),(65.0,71.0,'t_siluet',1,.12,.1,'eq=gamma=1.02:contrast=1.2:saturation=1.15'),(71.0,76.1,'ucus',.8,.1,.25,'eq=gamma=1.0:contrast=1.2:saturation=1.2'),(76.1,90.0,'logo',0,0,0,'eq=contrast=1.12:saturation=1.1,colorbalance=rm=.05:bm=.1:gm=-.02')]
def cards():
    import conv; from PIL import Image,ImageDraw,ImageFont
    os.makedirs('kart',exist_ok=True); F=ImageFont.truetype('D:/Unity/Projects/MysticAbyssIII/Assets/Resources/Fonts/Cinzel.ttf',68)
    for i,e in enumerate(EDL):
        if e[2][0]!='*': continue
        im=Image.new('RGB',(1920,1080)); d=ImageDraw.Draw(im); s=e[2][1:]; w=sum(d.textlength(c,font=F)+7 for c in s)-7; x=(1920-w)/2
        for c in s: d.text((x,540),c,font=F,fill=(226,220,210),anchor='ls'); x+=d.textlength(c,font=F)+7
        im.save(f'kart/{i}.png')
def seg(i):
    a,b,c,o,fi,fo,g=EDL[i]; n=round(b*FPS)-round(a*FPS); vf=[]
    if c[0]=='*': src=['-loop','1','-framerate',str(FPS),'-i',f'kart/{i}.png']; vf=[f"zoompan=z='1+0.0004*on':x='iw/2-iw/zoom/2':y='ih/2-ih/zoom/2':d=1:s=1920x1080:fps={FPS}",'scale=out_range=tv:out_color_matrix=bt709']
    else: src=['-framerate',str(FPS),'-start_number',str(round(o*FPS)),'-i',f'{K}/{c}/f%05d.jpg']; vf=['scale=in_range=full:out_range=tv:out_color_matrix=bt709',g,'vignette=PI/5.5']
    if fi: vf.append(f'fade=in:0:{max(1,round(fi*FPS))}')
    if fo: vf.append(f'fade=out:{n-round(fo*FPS)}:{round(fo*FPS)}')
    H=138; vf+=['tpad=stop_mode=clone:stop=60',f'drawbox=0:0:iw:{H}:black:fill',f'drawbox=0:ih-{H}:iw:{H}:black:fill','format=yuv420p']
    subprocess.run(['ffmpeg','-v','error','-y',*src,'-vf',','.join(x for x in vf if x),'-frames:v',str(n),'-r',str(FPS),'-c:v','libx264','-preset','veryfast','-crf','12',f'ara/{i:02d}.mp4'],check=True)
def black(n,p): subprocess.run(['ffmpeg','-v','error','-y','-f','lavfi','-i',f'color=black:s=1920x1080:r={FPS}','-frames:v',str(n),'-pix_fmt','yuv420p','-c:v','libx264','-preset','veryfast','-crf','12',p],check=True)
def video(out):
    os.makedirs('ara',exist_ok=True); cards()
    with cf.ThreadPoolExecutor(4) as e: list(e.map(seg,range(len(EDL))))
    L=[];t=0
    for i,e in enumerate(EDL):
        g=round(e[0]*FPS)-t
        if g>0: black(g,f'ara/b{i:02d}.mp4'); L.append(f'b{i:02d}.mp4')
        L.append(f'{i:02d}.mp4'); t=round(e[1]*FPS)
    open('ara/l.txt','w').write(''.join(f"file '{x}'\n" for x in L)); subprocess.run(['ffmpeg','-v','error','-y','-f','concat','-i','ara/l.txt','-i','fragman.wav','-map','0:v','-map','1:a','-c:v','libx264','-preset','fast','-crf','18','-pix_fmt','yuv420p','-color_range','tv','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-af','loudnorm=I=-15:TP=-1.2:LRA=20','-c:a','aac','-b:a','256k','-ar','48000','-t','90','-movflags','+faststart',out],check=True)
def ses():
    import numpy as np,wave; SR=44100;T=90;N=SR*T;rng=np.random.default_rng(3);Y=np.zeros((N,2)); A='D:/Unity/Projects/MysticAbyssIII/Assets/Resources/Audio/'
    def load(p): d=subprocess.run(['ffmpeg','-v','error','-i',p,'-ac','2','-ar',str(SR),'-f','f32le','-'],capture_output=True,check=True).stdout; return np.frombuffer(d,np.float32).reshape(-1,2).astype(float)
    def add(x,s,g):
        i=int(s*SR); x=x if x.ndim==2 else np.stack([x,x],1); n=min(len(x),N-i); Y[i:i+n]+=x[:n]*g
    def bed(p,a,b,g,fi=.8,fo=.8):
        x=load(A+p); n=int((b-a)*SR); x=np.concatenate([x]*(n//len(x)+1))[:n]; x=x/(np.sqrt((x**2).mean())+1e-9)*.1; k=np.arange(n)/SR; add(x*(np.clip(k/fi,0,1)*np.clip((b-a-k)/fo,0,1))[:,None],a,g)
    def lp(x,fc): X=np.fft.rfft(x); w=np.fft.rfftfreq(len(x),1/SR); return np.fft.irfft(X/(1+(w/fc)**4),len(x))
    m=load('D:/Unity/Downloads/v120/muz/fall-of-nightmares-epi__Fall_of_Nightmares__orchestral__mastered.wav'); add(m,4.0,.95)
    def beat(s,g):
        for o,q,k in ((0,1,1),(.27,.7,1.15)): n=int(1.2*SR); t=np.arange(n)/SR; x=np.sin(2*np.pi*np.cumsum(40*k+55*k*np.exp(-t*30))/SR)*np.exp(-t*6.5); x=np.tanh((x+lp(rng.normal(size=n),260)*np.exp(-t*30)*.8)*2.2); add(x,s+o,g*q)
    def boom(s,g,d=3.6): n=int(d*SR); t=np.arange(n)/SR; x=np.sin(2*np.pi*np.cumsum(33+45*np.exp(-t*9))/SR)*np.exp(-t*1.5)+lp(rng.normal(size=n),700)*np.exp(-t*9)*.9; add(np.tanh(x*1.6),s,g)
    def rise(a,b,g): n=int((b-a)*SR); t=np.arange(n)/n; x=lp(rng.normal(size=n),5000)-lp(rng.normal(size=n),500); x=x/np.abs(x).max()*t**3.2; add(x,a,g)
    for s,g in ((.8,.8),(2.3,.7),(4.2,.6),(6.6,.55),(86.7,.85)): beat(s,g)
    for s,g in ((9.3,.32),(21.1,.32),(35.9,.42),(43.5,.36),(51.6,.34),(59.6,.4),(65.0,.8),(71.0,.5),(76.1,.75),(81.3,.4)): boom(s,g)
    rise(61.8,65,.30); rise(73.6,76.1,.22)
    bed('amb_cave.ogg',0,16.4,1.0,1.5,.6); bed('amb_wind.ogg',16,23.2,.9); bed('fire.ogg',23.1,27.5,1.0,.3,.4); bed('amb_wind.ogg',27.2,53.8,.75,1,1); bed('fire.ogg',47.6,51.6,.7,.2,.5); bed('amb_wind.ogg',53.9,64.6,.7,1,1.5); bed('amb_wind.ogg',76,90,.55,2,2)
    w=load(A+'wolf_0.ogg'); add(w/np.abs(w).max(),32.4,.07)
    k=np.arange(N)/SR; Y*=np.minimum(1,(T-k)/1.2)[:,None]; Y=np.tanh(Y/np.percentile(np.abs(Y),99.95)*1.05)*.93
    f=wave.open('fragman.wav','wb'); f.setnchannels(2); f.setsampwidth(2); f.setframerate(SR); f.writeframes((Y*32767).astype('<i2').tobytes()); f.close(); print('10 sn guc',[round(float(np.sqrt((Y[i*SR*10:(i+1)*SR*10]**2).mean())),3) for i in range(9)])
K='kare'
if __name__=='__main__':
    if sys.argv[1] in('ses','hepsi'): ses()
    if sys.argv[1] in('video','hepsi'): video('MysticAbyssIII_Teaser_90.mp4')
