/* Bayer/weighted color metric adapted from retro-pixelizer (MIT); see license.
 * Camera fast path: average YUV blocks, convert once per logical pixel, use a
 * read-only RGB555 palette LUT, and fill aligned VYUY pairs with word stores.
 * This approximation replaces the upstream history-dependent RGB666 cache.
 */
#include "retro_fast.h"
static const uint8_t matrix[64]={
 0,48,12,60,3,51,15,63,32,16,44,28,35,19,47,31,
 8,56,4,52,11,59,7,55,40,24,36,20,43,27,39,23,
 2,50,14,62,1,49,13,61,34,18,46,30,33,17,45,29,
 10,58,6,54,9,57,5,53,42,26,38,22,41,25,37,21};
static uint8_t clip(int32_t x){return x<0?0:x>255?255:(uint8_t)x;}
static uint8_t dither(uint8_t c,uint8_t m){
 int32_t v=(int32_t)c*32+15*(int32_t)m-480;
 return v<=0?0:v>=8160?255:(uint8_t)((uint32_t)v>>5);
}
int rp_preview_rgb565(uint8_t *frame,uint32_t width,uint32_t height,
                     uint32_t stride,size_t bytes,uint32_t scale,
                     const RP_Palette *p,const uint8_t *lut,size_t lut_bytes){
 uint32_t x,y,dx,dy,mono=lut==0,shift=scale==2?2:0;size_t span;
 int32_t dark=0,range=0;
 if(!width||!height)return 0;
 if(!frame||!p||!p->count||p->count>64||width>8192||height>8192||stride>32768||
    (scale!=1&&scale!=2)||width%scale||height%scale||width*2>stride||
    (mono?p->count!=2:lut_bytes<RP_LUT5_BYTES))return -1;
 span=(size_t)height*stride;
 if(span>bytes||(uintptr_t)frame>UINTPTR_MAX-span)return -1;
 if(mono){
  dark=(77*p->rgb[0][0]+150*p->rgb[0][1]+29*p->rgb[0][2]+128)>>8;
  range=((77*p->rgb[1][0]+150*p->rgb[1][1]+29*p->rgb[1][2]+128)>>8)-dark;
  if(range<=0)return -1;
 }
 for(y=0;y<height;y+=scale)for(x=0;x<width;x+=scale){
  uint32_t sr=0,sg=0,sb=0,m,index,packed;const uint8_t *c;
  for(dy=0;dy<scale;dy++)for(dx=0;dx<scale;dx++){
   const uint8_t *q=frame+(y+dy)*stride+(x+dx)*2;
   uint32_t v=(uint32_t)q[0]|((uint32_t)q[1]<<8),r=v>>11,g=(v>>5)&63,b=v&31;
   sr+=(r<<3)|(r>>2);sg+=(g<<2)|(g>>4);sb+=(b<<3)|(b>>2);
  }
  sr=(sr+(shift?2:0))>>shift;sg=(sg+(shift?2:0))>>shift;sb=(sb+(shift?2:0))>>shift;
  m=matrix[((y>>(shift/2))&7)*8+((x>>(shift/2))&7)];
  if(mono){
   int32_t yy=(int32_t)((77*sr+150*sg+29*sb+128)>>8);
   index=(yy-dark)*128>(int32_t)((2*m+1)*(uint32_t)range)?1u:0u;
  }else{
   uint32_t key=((uint32_t)(dither((uint8_t)sr,m)>>3)<<10)|((uint32_t)(dither((uint8_t)sg,m)>>3)<<5)|(dither((uint8_t)sb,m)>>3);
   index=lut[key];if(index>=p->count)return -1;
  }
  c=p->rgb[index];packed=((uint32_t)(c[0]>>3)<<11)|((uint32_t)(c[1]>>2)<<5)|(c[2]>>3);
  for(dy=0;dy<scale;dy++)for(dx=0;dx<scale;dx++){
   uint8_t *q=frame+(y+dy)*stride+(x+dx)*2;q[0]=(uint8_t)packed;q[1]=(uint8_t)(packed>>8);
  }
 }
 return 0;
}
int rp_fast_lut5(uint8_t *lut,size_t bytes,const RP_Palette *p){
 uint32_t key,i;
 if(!lut||bytes<RP_LUT5_BYTES||!p||!p->count||p->count>64)return -1;
 for(key=0;key<RP_LUT5_BYTES;key++){
  int32_t r=(int32_t)(((key>>10)&31)*8+4),g=(int32_t)(((key>>5)&31)*8+4),b=(int32_t)((key&31)*8+4);
  uint32_t best=UINT32_MAX;uint8_t index=0;
  for(i=0;i<p->count;i++){
   int32_t mean=(r+p->rgb[i][0])>>1,dr=r-p->rgb[i][0],dg=g-p->rgb[i][1],db=b-p->rgb[i][2];
   uint32_t dist=(uint32_t)((((512+mean)*dr*dr)>>8)+4*dg*dg+(((767-mean)*db*db)>>8));
   if(dist<best){best=dist;index=(uint8_t)i;}
  }
  lut[key]=index;
 }
 return 0;
}
int rp_fast_vyuy422(uint8_t *frame,uint32_t width,uint32_t height,
                   uint32_t stride,size_t bytes,uint32_t scale,
                   const RP_Palette *p,const uint8_t *lut,size_t lut_bytes){
 uint32_t x,y,dx,dy,shift;size_t span;
 if(!width||!height)return 0;
 if(!frame||!p||!p->count||p->count>64||!lut||lut_bytes<RP_LUT5_BYTES||
    width>8192||height>8192||stride>32768||(scale!=2&&scale!=4)||
    width%scale||height%scale||width*2>stride)return -1;
 span=(size_t)height*stride;
 if(span>bytes||(uintptr_t)frame>UINTPTR_MAX-span)return -1;
 shift=scale==4?4:2;
 for(y=0;y<height;y+=scale)for(x=0;x<width;x+=scale){
  uint32_t sy=0,su=0,sv=0,key;int32_t yy,u,v,r,g,b;uint8_t m,index;const uint8_t *color;
  for(dy=0;dy<scale;dy++){
   const uint8_t *row=frame+(y+dy)*stride+x*2;
   for(dx=0;dx<scale;dx+=2){
    const uint8_t *q=row+dx*2;sv+=q[0];sy+=(uint32_t)q[1]+q[3];su+=q[2];
   }
  }
  yy=(int32_t)((sy+(1u<<(shift-1)))>>shift);
  u=(int32_t)((su+(1u<<(shift-2)))>>(shift-1))-128;
  v=(int32_t)((sv+(1u<<(shift-2)))>>(shift-1))-128;
  r=clip(yy+((359*v+128)>>8));g=clip(yy-((88*u+183*v+128)>>8));b=clip(yy+((454*u+128)>>8));
  m=matrix[((y>>(shift>>1))&7)*8+((x>>(shift>>1))&7)];
  key=((uint32_t)(dither((uint8_t)r,m)>>3)<<10)|((uint32_t)(dither((uint8_t)g,m)>>3)<<5)|(dither((uint8_t)b,m)>>3);
  index=lut[key];if(index>=p->count)return -1;color=p->rgb[index];r=color[0];g=color[1];b=color[2];
  yy=clip((77*r+150*g+29*b+128)>>8);u=clip(128+((-43*r-85*g+128*b+128)>>8));v=clip(128+((128*r-107*g-21*b+128)>>8));
  key=(uint32_t)v|((uint32_t)yy<<8)|((uint32_t)u<<16)|((uint32_t)yy<<24);
  for(dy=0;dy<scale;dy++){
   uint8_t *row=frame+(y+dy)*stride+x*2;
   if(!((uintptr_t)row&3))for(dx=0;dx<scale;dx+=2)((uint32_t *)row)[dx/2]=key;
   else for(dx=0;dx<scale;dx+=2){row[dx*2]=(uint8_t)v;row[dx*2+1]=(uint8_t)yy;row[dx*2+2]=(uint8_t)u;row[dx*2+3]=(uint8_t)yy;}
  }
 }
 return 0;
}

int rp_fast_mono_vyuy422(uint8_t *frame,uint32_t width,uint32_t height,
                        uint32_t stride,size_t bytes,uint32_t scale,const RP_Palette *p){
 uint32_t x,y,dx,dy,i,shift,packed[2],levels[2];size_t span;
 if(!width||!height)return 0;
 if(!frame||!p||p->count!=2||width>8192||height>8192||stride>32768||
    (scale!=2&&scale!=4)||width%scale||height%scale||width*2>stride)return -1;
 span=(size_t)height*stride;
 if(span>bytes||(uintptr_t)frame>UINTPTR_MAX-span)return -1;
 for(i=0;i<2;i++){
  int32_t r=p->rgb[i][0],g=p->rgb[i][1],b=p->rgb[i][2];
  uint32_t yy=clip((77*r+150*g+29*b+128)>>8);
  uint32_t u=clip(128+((-43*r-85*g+128*b+128)>>8));
  uint32_t v=clip(128+((128*r-107*g-21*b+128)>>8));
  levels[i]=yy;packed[i]=v|(yy<<8)|(u<<16)|(yy<<24);
 }
 if(levels[1]<=levels[0])return -1;
 shift=scale==4?4:2;
 for(y=0;y<height;y+=scale)for(x=0;x<width;x+=scale){
  uint32_t sy=0,m,key;int32_t yy;
  for(dy=0;dy<scale;dy++){
   const uint8_t *row=frame+(y+dy)*stride+x*2;
   for(dx=0;dx<scale;dx+=2)sy+=(uint32_t)row[dx*2+1]+row[dx*2+3];
  }
  yy=(int32_t)((sy+(1u<<(shift-1)))>>shift)-(int32_t)levels[0];
  m=matrix[((y>>(shift>>1))&7)*8+((x>>(shift>>1))&7)];
  key=packed[yy*128>(int32_t)((2*m+1)*(levels[1]-levels[0]))?1:0];
  for(dy=0;dy<scale;dy++){
   uint8_t *row=frame+(y+dy)*stride+x*2;
   if(!((uintptr_t)row&3))for(dx=0;dx<scale;dx+=2)((uint32_t *)row)[dx/2]=key;
   else for(dx=0;dx<scale;dx+=2){
    row[dx*2]=(uint8_t)key;row[dx*2+1]=(uint8_t)(key>>8);
    row[dx*2+2]=(uint8_t)(key>>16);row[dx*2+3]=(uint8_t)(key>>24);
   }
  }
 }
 return 0;
}

int rp_detail_vyuy422(uint8_t *frame,uint32_t width,uint32_t height,
                     uint32_t stride,size_t bytes,const RP_Palette *p,
                     const uint8_t *lut,size_t lut_bytes){
 uint32_t x,y,k,mono;size_t span;uint8_t yy_out[2],u_out[2],v_out[2];
 if(!width||!height)return 0;
 mono=lut==0;
 if(!frame||!p||!p->count||p->count>64||width>8192||height>8192||stride>32768||
    width%2||width*2>stride||(mono?p->count!=2:lut_bytes<RP_LUT5_BYTES))return -1;
 span=(size_t)height*stride;
 if(span>bytes||(uintptr_t)frame>UINTPTR_MAX-span)return -1;
 for(y=0;y<height;y++)for(x=0;x<width;x+=2){
  uint8_t *q=frame+y*stride+x*2;int32_t u=(int32_t)q[2]-128,v=(int32_t)q[0]-128;
  for(k=0;k<2;k++){
   uint32_t m=matrix[(y&7)*8+((x+k)&7)],index;int32_t r,g,b,yy=q[1+2*k];const uint8_t *c;
   if(mono){
    int32_t a=(77*p->rgb[0][0]+150*p->rgb[0][1]+29*p->rgb[0][2]+128)>>8;
    int32_t z=(77*p->rgb[1][0]+150*p->rgb[1][1]+29*p->rgb[1][2]+128)>>8;
    if(z<=a)return -1;
    index=(yy-a)*128>(int32_t)((2*m+1)*(z-a))?1u:0u;
   }else{
    r=clip(yy+((359*v+128)>>8));g=clip(yy-((88*u+183*v+128)>>8));b=clip(yy+((454*u+128)>>8));
    index=lut[((uint32_t)(dither((uint8_t)r,m)>>3)<<10)|((uint32_t)(dither((uint8_t)g,m)>>3)<<5)|(dither((uint8_t)b,m)>>3)];
    if(index>=p->count)return -1;
   }
   c=p->rgb[index];r=c[0];g=c[1];b=c[2];
   yy_out[k]=clip((77*r+150*g+29*b+128)>>8);
   u_out[k]=clip(128+((-43*r-85*g+128*b+128)>>8));
   v_out[k]=clip(128+((128*r-107*g-21*b+128)>>8));
  }
  q[0]=(uint8_t)(((uint32_t)v_out[0]+v_out[1]+1)>>1);q[1]=yy_out[0];
  q[2]=(uint8_t)(((uint32_t)u_out[0]+u_out[1]+1)>>1);q[3]=yy_out[1];
 }
 return 0;
}
