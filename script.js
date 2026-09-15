'use strict';

/* ==========================================================
   МАТЕМАТИКА ПЕРЕВОДА ЦВЕТОВ (не трогает страницу вообще)
   ========================================================== */
const ColorModel = (() => {

  // sRGB гамма-коррекция (формулы из методички)
  function linearize(c){ return c <= 0.04045 ? c/12.92 : Math.pow((c+0.055)/1.055, 2.4); }
  function delinearize(c){ return c <= 0.0031308 ? 12.92*c : 1.055*Math.pow(c, 1/2.4) - 0.055; }

  // умножение матрицы 3x3 на вектор
  function matVec3(m, v){
    return [
      m[0][0]*v[0]+m[0][1]*v[1]+m[0][2]*v[2],
      m[1][0]*v[0]+m[1][1]*v[1]+m[1][2]*v[2],
      m[2][0]*v[0]+m[2][1]*v[1]+m[2][2]*v[2],
    ];
  }
  // обратная матрица 3x3 (нужна для перехода в обратную сторону)
  function matInv3(m){
    const [[a,b,c],[d,e,f],[g,h,i]] = m;
    const A=e*i-f*h, B=-(d*i-f*g), C=d*h-e*g;
    const D=-(b*i-c*h), E=a*i-c*g, F=-(a*h-b*g);
    const G=b*f-c*e, H=-(a*f-c*d), I=a*e-b*d;
    const det = a*A + b*B + c*C;
    return [[A/det,D/det,G/det],[B/det,E/det,H/det],[C/det,F/det,I/det]];
  }
  const xyToXYZ = ([x,y]) => [x/y, 1, (1-x-y)/y];

  // характеристики sRGB (не зависят от выбранного источника света)
  const PRIMARIES = { r:[0.6400,0.3300], g:[0.3000,0.6000], b:[0.1500,0.0600] };
  // хроматичность точек белого для трёх стандартов освещения
  const WHITE_XY  = { D65:[0.31271,0.32902], D50:[0.34567,0.35850], E:[1/3,1/3] };

  function whitePoint(illuminant){ return xyToXYZ(WHITE_XY[illuminant]); }

  // строим матрицу RGB->XYZ заново под выбранный источник света
  // (никаких зашитых готовых матриц)
  function buildRgbToXyz(illuminant){
    const Xw = whitePoint(illuminant);
    const Xr = xyToXYZ(PRIMARIES.r), Xg = xyToXYZ(PRIMARIES.g), Xb = xyToXYZ(PRIMARIES.b);
    const S = [[Xr[0],Xg[0],Xb[0]],[Xr[1],Xg[1],Xb[1]],[Xr[2],Xg[2],Xb[2]]];
    const [Sr,Sg,Sb] = matVec3(matInv3(S), Xw);
    return [
      [Sr*Xr[0], Sg*Xg[0], Sb*Xb[0]],
      [Sr*Xr[1], Sg*Xg[1], Sb*Xb[1]],
      [Sr*Xr[2], Sg*Xg[2], Sb*Xb[2]],
    ];
  }
  const matrixCache = {};
  function getMatrix(illuminant){ return matrixCache[illuminant] || (matrixCache[illuminant] = buildRgbToXyz(illuminant)); }

  // RGB <-> HSV
  function rgbToHsv(r,g,b){
    r/=255; g/=255; b/=255;
    const max=Math.max(r,g,b), min=Math.min(r,g,b), d=max-min;
    let h=0;
    if(d!==0){
      if(max===r) h = 60*(((g-b)/d)%6);
      else if(max===g) h = 60*((b-r)/d+2);
      else h = 60*((r-g)/d+4);
    }
    if(h<0) h+=360;
    return { h, s: max===0?0:d/max, v: max };
  }
  function hsvToRgb(h,s,v){
    h = ((h%360)+360)%360;
    const c=v*s, x=c*(1-Math.abs((h/60)%2-1)), m=v-c;
    let t;
    if(h<60) t=[c,x,0]; else if(h<120) t=[x,c,0]; else if(h<180) t=[0,c,x];
    else if(h<240) t=[0,x,c]; else if(h<300) t=[x,0,c]; else t=[c,0,x];
    return { r:(t[0]+m)*255, g:(t[1]+m)*255, b:(t[2]+m)*255 };
  }

  // если после пересчёта цвет вышел за пределы RGB — исправляем
  function gamutMap(lin, strategy){
    let arr = lin.slice();
    const outOfGamut = arr.some(v => v < -1e-6 || v > 1+1e-6);
    if(strategy === 'scale'){
      arr = arr.map(v => Math.max(0,v));
      const maxV = Math.max(...arr, 1);
      if(maxV > 1) arr = arr.map(v => v/maxV);
    } else {
      arr = arr.map(v => Math.min(1, Math.max(0,v)));
    }
    return { rgb: arr, outOfGamut };
  }

  // RGB <-> XYZ
  function rgbToXyz(r,g,b, illuminant){
    const lin = [linearize(r/255), linearize(g/255), linearize(b/255)];
    const [X,Y,Z] = matVec3(getMatrix(illuminant), lin);
    return { x:X*100, y:Y*100, z:Z*100 };
  }
  function xyzToRgb(x,y,z, illuminant, strategy){
    const lin = matVec3(matInv3(getMatrix(illuminant)), [x/100, y/100, z/100]);
    const out = gamutMap(lin, strategy);
    const rgb = out.rgb.map(v => delinearize(v)*255);
    return { r:rgb[0], g:rgb[1], b:rgb[2], outOfGamut: out.outOfGamut };
  }

  // XYZ <-> LAB
  function fLab(t){ return t > 0.008856 ? Math.cbrt(t) : (7.787*t + 16/116); }
  function fLabInv(t){ const t3=t*t*t; return t3 > 0.008856 ? t3 : (t-16/116)/7.787; }

  function xyzToLab(x,y,z, illuminant){
    const [Xn,Yn,Zn] = whitePoint(illuminant).map(v=>v*100);
    const fx=fLab(x/Xn), fy=fLab(y/Yn), fz=fLab(z/Zn);
    return { l:116*fy-16, a:500*(fx-fy), b:200*(fy-fz) };
  }
  function labToXyz(l,a,b, illuminant){
    const [Xn,Yn,Zn] = whitePoint(illuminant).map(v=>v*100);
    const fy=(l+16)/116, fx=fy+a/500, fz=fy-b/200;
    return { x:fLabInv(fx)*Xn, y:fLabInv(fy)*Yn, z:fLabInv(fz)*Zn };
  }

  return { rgbToHsv, hsvToRgb, rgbToXyz, xyzToRgb, xyzToLab, labToXyz, whitePoint };
})();

/* ==========================================================
   Дальше — только код страницы. Если этого файла не подключить
   к странице (например, использовать ColorModel отдельно для тестов),
   ничего ниже не выполнится и не сломается.
   ========================================================== */
if (document.getElementById('sR')) {

  const state = { r: 64, g: 156, b: 255, illuminant: 'D65', gamut: 'clip', outOfGamut: false };
  const clamp = (v,min,max) => Math.min(max, Math.max(min, v));
  const toHex = (r,g,b) => '#' + [r,g,b].map(n => clamp(Math.round(n),0,255).toString(16).padStart(2,'0')).join('');
  const $ = id => document.getElementById(id);

  function setFromRgb(r,g,b){
    state.r = clamp(Math.round(r),0,255);
    state.g = clamp(Math.round(g),0,255);
    state.b = clamp(Math.round(b),0,255);
    state.outOfGamut = false;
    render('rgb');
  }
  function setFromHsv(h,s,v){
    const c = ColorModel.hsvToRgb(h,s,v);
    state.r = clamp(Math.round(c.r),0,255);
    state.g = clamp(Math.round(c.g),0,255);
    state.b = clamp(Math.round(c.b),0,255);
    state.outOfGamut = false;
    render('hsv');
  }
  function setFromLab(l,a,b){
    const xyz = ColorModel.labToXyz(l,a,b, state.illuminant);
    const c = ColorModel.xyzToRgb(xyz.x, xyz.y, xyz.z, state.illuminant, state.gamut);
    state.r = clamp(Math.round(c.r),0,255);
    state.g = clamp(Math.round(c.g),0,255);
    state.b = clamp(Math.round(c.b),0,255);
    state.outOfGamut = c.outOfGamut;
    render('lab');
  }

  function gradCss(points){ return 'linear-gradient(to right,' + points.map(p => toHex(p[0],p[1],p[2])).join(',') + ')'; }
  function sample(n, fn){ const out=[]; for(let i=0;i<n;i++) out.push(fn(i/(n-1))); return out; }

  function render(source){
    const { r, g, b, illuminant, gamut, outOfGamut } = state;
    const hsv = ColorModel.rgbToHsv(r,g,b);
    const xyz = ColorModel.rgbToXyz(r,g,b, illuminant);
    const lab = ColorModel.xyzToLab(xyz.x, xyz.y, xyz.z, illuminant);
    const hex = toHex(r,g,b);

    $('swatch').style.background = hex;
    $('hexOut').textContent = hex;
    $('rgbOut').textContent = `rgb(${r}, ${g}, ${b})`;
    $('warning').classList.toggle('show', outOfGamut);
    $('warnStrategy').textContent = gamut;

    if (source !== 'rgb') {
      $('sR').value=r; $('nR').value=r; $('sG').value=g; $('nG').value=g; $('sB').value=b; $('nB').value=b;
    }
    $('nativePicker').value = hex;
    $('trackR').style.background = gradCss(sample(6, t => [t*255, g, b]));
    $('trackG').style.background = gradCss(sample(6, t => [r, t*255, b]));
    $('trackB').style.background = gradCss(sample(6, t => [r, g, t*255]));

    const H = source==='hsv' ? Number($('sH').value) : hsv.h;
    const S = source==='hsv' ? Number($('sS').value)/100 : hsv.s;
    const V = source==='hsv' ? Number($('sV').value)/100 : hsv.v;
    if (source !== 'hsv') {
      $('sH').value=Math.round(hsv.h); $('nH').value=Math.round(hsv.h);
      $('sS').value=Math.round(hsv.s*100); $('nS').value=Math.round(hsv.s*100);
      $('sV').value=Math.round(hsv.v*100); $('nV').value=Math.round(hsv.v*100);
    }
    $('trackH').style.background = gradCss(sample(12, t => { const c=ColorModel.hsvToRgb(t*360,S,V); return [c.r,c.g,c.b]; }));
    $('trackS').style.background = gradCss(sample(6, t => { const c=ColorModel.hsvToRgb(H,t,V); return [c.r,c.g,c.b]; }));
    $('trackV').style.background = gradCss(sample(6, t => { const c=ColorModel.hsvToRgb(H,S,t); return [c.r,c.g,c.b]; }));

    const L = source==='lab' ? Number($('sL').value) : lab.l;
    const A = source==='lab' ? Number($('sA').value) : lab.a;
    const Bv = source==='lab' ? Number($('sBb').value) : lab.b;
    if (source !== 'lab') {
      $('sL').value=Math.round(lab.l); $('nL').value=Math.round(lab.l);
      $('sA').value=Math.round(lab.a); $('nA').value=Math.round(lab.a);
      $('sBb').value=Math.round(lab.b); $('nBb').value=Math.round(lab.b);
    }
    $('trackL').style.background = gradCss(sample(8, t => labRgbClip(t*100, A, Bv)));
    $('trackA').style.background = gradCss(sample(8, t => labRgbClip(L, -128+t*255, Bv)));
    $('trackBb').style.background = gradCss(sample(8, t => labRgbClip(L, A, -128+t*255)));
  }

  function labRgbClip(l,a,b){
    const xyz = ColorModel.labToXyz(l,a,b, state.illuminant);
    const c = ColorModel.xyzToRgb(xyz.x, xyz.y, xyz.z, state.illuminant, 'clip');
    return [c.r, c.g, c.b];
  }

  function bindPair(sliderId, numId, onChange){
    const s = $(sliderId), n = $(numId);
    s.addEventListener('input', () => { n.value = s.value; onChange(); });
    n.addEventListener('change', () => { s.value = n.value; onChange(); });
  }
  bindPair('sR','nR', () => setFromRgb(Number($('sR').value), state.g, state.b));
  bindPair('sG','nG', () => setFromRgb(state.r, Number($('sG').value), state.b));
  bindPair('sB','nB', () => setFromRgb(state.r, state.g, Number($('sB').value)));

  const hsvChange = () => setFromHsv(Number($('sH').value), Number($('sS').value)/100, Number($('sV').value)/100);
  bindPair('sH','nH', hsvChange); bindPair('sS','nS', hsvChange); bindPair('sV','nV', hsvChange);

  const labChange = () => setFromLab(Number($('sL').value), Number($('sA').value), Number($('sBb').value));
  bindPair('sL','nL', labChange); bindPair('sA','nA', labChange); bindPair('sBb','nBb', labChange);

  $('nativePicker').addEventListener('input', () => {
    const hex = $('nativePicker').value;
    setFromRgb(parseInt(hex.slice(1,3),16), parseInt(hex.slice(3,5),16), parseInt(hex.slice(5,7),16));
  });

  function wireGroup(groupEl, onPick){
    groupEl.querySelectorAll('button').forEach(btn => {
      btn.addEventListener('click', () => {
        groupEl.querySelectorAll('button').forEach(b => b.classList.remove('active'));
        btn.classList.add('active');
        onPick(btn.dataset.v);
      });
    });
  }
  wireGroup($('illGroup'), v => { state.illuminant = v; state.outOfGamut = false; render(null); });
  wireGroup($('gamutGroup'), v => { state.gamut = v; render(null); });

  render(null);
}
