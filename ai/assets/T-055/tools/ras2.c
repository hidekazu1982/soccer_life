#include <math.h>
#include <stdlib.h>
#include <string.h>
typedef unsigned char u8;
typedef struct{float x,y,z,u,v,nx,ny,nz;}P;
/* cam space: x right,y up,z depth */
static void tri(P*a,P*b,P*c,int W,int H,float f,u8*col,float*zb,u8*st,const u8*tex,int tw,int th,const float*rgb,const float*shade,const float*L,int mode,int cull,float zbias){
 P*q[3]={a,b,c};float sx[3],sy[3],iz[3];
 for(int i=0;i<3;i++){iz[i]=1/q[i]->z;sx[i]=W*.5f+f*q[i]->x*iz[i];sy[i]=H*.5f-f*q[i]->y*iz[i];}
 float ar=(sx[1]-sx[0])*(sy[2]-sy[0])-(sx[2]-sx[0])*(sy[1]-sy[0]);
 if(fabsf(ar)<1e-6f)return; /* front: ar<0 (ccw in y-up) */
 if(cull==1&&ar>0)return; if(cull==2&&ar<0)return;
 int x0=fmaxf(0,floorf(fminf(sx[0],fminf(sx[1],sx[2])))),x1=fminf(W-1,ceilf(fmaxf(sx[0],fmaxf(sx[1],sx[2]))));
 int y0=fmaxf(0,floorf(fminf(sy[0],fminf(sy[1],sy[2])))),y1=fminf(H-1,ceilf(fmaxf(sy[0],fmaxf(sy[1],sy[2]))));
 float ia=1/ar;
 for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
  float px=x+.5f,py=y+.5f;
  float w0=((sx[1]-px)*(sy[2]-py)-(sx[2]-px)*(sy[1]-py))*ia;
  float w1=((sx[2]-px)*(sy[0]-py)-(sx[0]-px)*(sy[2]-py))*ia;float w2=1-w0-w1;
  if(w0<0||w1<0||w2<0)continue;
  float z=1/(w0*iz[0]+w1*iz[1]+w2*iz[2]);int k=y*W+x;
  float am=1;if(z-zbias>=zb[k]){if(mode==5&&z-zb[k]<.14f)am=.6f;else continue;}
  float p0=w0*iz[0]*z,p1=w1*iz[1]*z,p2=w2*iz[2]*z;
  if(mode==3){if(!st[k]){st[k]=1;for(int c=0;c<3;c++)col[k*3+c]=col[k*3+c]*rgb[c];}continue;}
  float r=mode==6?1:rgb[0],g=mode==6?1:rgb[1],bb=mode==6?1:rgb[2],al=1;
  if(tex){float u=p0*a->u+p1*b->u+p2*c->u,v=p0*a->v+p1*b->v+p2*c->v;
   u-=floorf(u);v-=floorf(v);float fx=u*tw-.5f,fy=(1-v)*th-.5f;int ix=floorf(fx),iy=floorf(fy);float ax=fx-ix,ay=fy-iy;float s[4]={0};
   for(int j=0;j<2;j++)for(int i=0;i<2;i++){const u8*t=tex+4*(((iy+j+th)%th)*tw+(ix+i+tw)%tw);float w=(i?ax:1-ax)*(j?ay:1-ay);for(int c=0;c<4;c++)s[c]+=w*t[c];}
   if(mode==2){if(s[3]<127)continue;}al=s[3]/255*am;if((mode==4||mode==5)&&al<.02f)continue;
   r*=s[0]/255;g*=s[1]/255;bb*=s[2]/255;}
  if(shade&&mode==6){float nx=p0*a->nx+p1*b->nx+p2*c->nx,ny=p0*a->ny+p1*b->ny+p2*c->ny,nz=p0*a->nz+p1*b->nz+p2*c->nz;float d=(nx*L[0]+ny*L[1]+nz*L[2])/sqrtf(nx*nx+ny*ny+nz*nz+1e-9f);float t=(d+.55f)/1.55f;t=t<0?0:t>1?1:t;t=t*t*(3-2*t);r*=shade[0]+(rgb[0]-shade[0])*t;g*=shade[1]+(rgb[1]-shade[1])*t;bb*=shade[2]+(rgb[2]-shade[2])*t;}else if(shade&&mode!=1){float nx=p0*a->nx+p1*b->nx+p2*c->nx,ny=p0*a->ny+p1*b->ny+p2*c->ny,nz=p0*a->nz+p1*b->nz+p2*c->nz;
   float d=(nx*L[0]+ny*L[1]+nz*L[2])/sqrtf(nx*nx+ny*ny+nz*nz+1e-9f);float t=(d+.05f)/.10f;t=t<0?0:t>1?1:t;
   r*=shade[0]+(1-shade[0])*t;g*=shade[1]+(1-shade[1])*t;bb*=shade[2]+(1-shade[2])*t;}
  if(mode==4||mode==5){float q[3]={r,g,bb};for(int c=0;c<3;c++)col[k*3+c]=fminf(255,q[c]*255*al+col[k*3+c]*(1-al));if(mode==4&&al>.5f)zb[k]=z-zbias;continue;}
  zb[k]=z;col[k*3]=fminf(255,r*255);col[k*3+1]=fminf(255,g*255);col[k*3+2]=fminf(255,bb*255);}
}
void draw(int n,const float*C,const float*UV,const float*N,int W,int H,float f,u8*col,float*zb,u8*st,const u8*tex,int tw,int th,const float*rgb,const float*shade,const float*L,int mode,int cull,float zbias){
 const float NZ=.05f;
 for(int i=0;i<n;i++){P p[3],o[4];int m=0;
  for(int j=0;j<3;j++){const float*c=C+(i*3+j)*3;p[j]=(P){c[0],c[1],c[2],0,0,0,0,0};if(UV){p[j].u=UV[(i*3+j)*2];p[j].v=UV[(i*3+j)*2+1];}if(N){p[j].nx=N[(i*3+j)*3];p[j].ny=N[(i*3+j)*3+1];p[j].nz=N[(i*3+j)*3+2];}}
  for(int j=0;j<3;j++){P*a=&p[j],*b=&p[(j+1)%3];if(a->z>NZ)o[m++]=*a;if((a->z>NZ)!=(b->z>NZ)){float t=(NZ-a->z)/(b->z-a->z);P q;float*A=(float*)a,*B=(float*)b,*Q=(float*)&q;for(int k=0;k<8;k++)Q[k]=A[k]+t*(B[k]-A[k]);q.z=NZ+1e-5f;o[m++]=q;}}
  for(int j=2;j<m;j++)tri(&o[0],&o[j-1],&o[j],W,H,f,col,zb,st,tex,tw,th,rgb,shade,L,mode,cull,zbias);}
}
