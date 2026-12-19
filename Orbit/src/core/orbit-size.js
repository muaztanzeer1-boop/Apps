exports.fitBounds=function(area,land,fraction){
 const ratio=land?16/9:9/16;
 const h=Math.min(area.height*fraction-82,area.width*fraction/ratio);
 const width=Math.min(area.width,Math.max(320,Math.round(h*ratio)));
 const height=Math.min(area.height,Math.max(230,Math.round(h)+82));
 return {width,height,x:area.x+Math.floor((area.width-width)/2),y:area.y+Math.floor((area.height-height)/2)};
};
