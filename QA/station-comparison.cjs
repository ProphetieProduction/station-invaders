// Build contact sheets from unmodified left-eye PNGs after the emulator exits.
// Pass the previous capture directory as the only argument.
const fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict');
const unity=path.resolve(__dirname,'../Unity');
const sharp=require(path.join(unity,'Logs/Fitting/node_modules/sharp'));
const current=path.join(unity,'Logs/StationPico');
const prior=path.resolve(process.argv[2]);
const latest=fs.statSync(path.join(current,'preview-sha256.json')).mtimeMs;

async function sheet(output,names,compare=true){
    const width=324,height=576,layers=[];
    for(const [row,dir] of (compare?[prior,current]:[current]).entries()){
        for(const [index,name] of names.entries()){
            const src=path.join(dir,name+'.png');
            const time=fs.statSync(src).mtimeMs;
            assert(dir===current?time>=latest:time<latest,'Check capture date '+src);
            const image=sharp(src);
            const {width:w,height:h}=await image.metadata();
            assert(w>0 && h>0 && w*16===h*9,'Unexpected eye frame '+src);
            const input=await image.resize(width,height,{fit:'contain'}).png().toBuffer();
            layers.push({input,left:width*index,top:height*row});
        }
    }
    const create={width:width*names.length,height:height*(compare?2:1),channels:3,background:'black'};
    await sharp({create}).composite(layers).png().toFile(path.join(current,output+'.png'));
}
async function main(){
    await sheet('GelComparison',['ArtGel','ArtCulture','CampaignGround2','CampaignDraw2','CampaignRelease2']);
    await sheet('FoamReview',['ArtGel','ArtSplat','ArtMemory','ArtRest'],false);
    await sheet('StationComparison',['CampaignGarden1','CampaignDraw1','CampaignApex1','CampaignLanding1','ArtComparator']);
    await sheet('LabComparison',['ArtHabitat','ArtR12','ArtCulture','ArtGel']);
    await sheet('ReleaseComparison',['CampaignDraw2','CampaignRelease2']);
    await sheet('SecondRescue',['CampaignGround2','CampaignLanding2','CampaignJet','CampaignR12Scan2','CampaignRescue2'],false);
}
main().catch(e=>{console.error(e);process.exitCode=1;});
