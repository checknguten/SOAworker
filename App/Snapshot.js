// JDownloader EventScripter, Interval trigger (15000 ms), synchronous.
// Set this to SOAworker's private data directory. No URLs or usernames exported.
var target = "C:/Users/CHANGE_ME/AppData/Local/SOAworker/jd.json";
var packages = callAPI("downloadsV2","queryPackages",{});
var names = {}, ids = [], snapshot = {files:[],accounts:[]};
packages.forEach(function(p){
    if (/^SOA-[a-f0-9]{32}$/.test(p.name)) {
        names[p.uuid]=p.name;
        ids.push(p.uuid);
    }
});
if(ids.length) {
    var links=callAPI("downloadsV2","queryLinks",{packageUUIDs:ids,bytesLoaded:true,bytesTotal:true,
        speed:true,finished:true,skipped:true,host:true,availability:true,extractionStatus:true});
    links.forEach(function(l){
        if(names[l.packageUUID]) snapshot.files.push({package:names[l.packageUUID],id:String(l.uuid),
            name:l.name,host:l.host,loaded:l.bytesLoaded||0,size:l.bytesTotal||0,speed:l.speed||0,
            finished:!!l.finished,skipped:!!l.skipped,availability:l.availability,extraction:l.extractionStatus});
    });
}
var accounts=callAPI("accountsV2","listAccounts",{enabled:true,valid:true,error:true,trafficLeft:true,trafficMax:true,validUntil:true});
accounts.forEach(function(a){
    snapshot.accounts.push({host:a.hostname,enabled:!!a.enabled,valid:!!a.valid,error:a.errorType,
        trafficLeft:a.trafficLeft||0,trafficMax:a.trafficMax||0,validUntil:a.validUntil||0});
});
writeFile(target,JSON.stringify(snapshot),false);
