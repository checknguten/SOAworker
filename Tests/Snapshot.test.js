const vm = require("node:vm");
const fs = require("node:fs");
const assert = require("node:assert/strict");
const packageName = "SOA-" + "0".repeat(32);
let report;
const context = {
    callAPI(namespace, method, query) {
        switch (namespace + "/" + method) {
            case "downloadsV2/queryPackages":
                return [{uuid: 2, name: "Personal"}, {uuid: 3, name: packageName}];
            case "downloadsV2/queryLinks":
                assert.equal(String(query.packageUUIDs), "3");
                return [{packageUUID: 2, name: "private"}, {packageUUID: 3, name: "fixture", uuid: 8, bytesLoaded: 12}];
            case "accountsV2/listAccounts":
                return [{hostname: "example.invalid", username: "private", valid: true}];
            default: throw new Error("Unexpected API call");
        }
    },
    writeFile(file, content, append) {
        assert.equal(append,false);
        assert(!content.includes("private"));
        report=JSON.parse(content);
    }
};
vm.runInNewContext(fs.readFileSync("App/Snapshot.js","utf8"),context);
assert.equal(report.files.length,1);
assert.equal(report.files[0].loaded,12);
assert.equal(report.accounts[0].host,"example.invalid");
console.log("PASS  read-only JDownloader bridge fixture");
