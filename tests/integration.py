"""Run against the local API with a disposable PostgreSQL fixture."""
from concurrent.futures import ThreadPoolExecutor
import json
from urllib.request import Request, urlopen
from urllib.error import HTTPError
import unittest

BASE="http://127.0.0.1:5080"
def req(path,method="GET",body=None):
    request=Request(BASE+path,data=json.dumps(body).encode() if body is not None else None,
                    headers={"Content-Type":"application/json"},method=method)
    try:
        with urlopen(request,timeout=8) as res: return res.status,json.loads(res.read())
    except HTTPError as err:
        return err.code,None

class ProcurementTests(unittest.TestCase):
    def test_concurrency_audit_and_validation(self):
        self.assertEqual(req("/api/purchases","POST",{"title":"bad","amount":0})[0],400)
        status, item=req("/api/purchases","POST",{"title":"Synthetic purchase","amount":42.50})
        self.assertEqual(status,201)
        path="/api/purchases/"+item["id"]
        self.assertEqual(req(path+"/status","PATCH",{"target":"approved","version":1})[0],409)
        self.assertEqual(req(path+"/status","PATCH",{"target":"submitted","version":1})[0],200)
        with ThreadPoolExecutor(max_workers=2) as pool:
            results=list(pool.map(lambda target:req(path+"/status","PATCH",{"target":target,"version":2})[0],["approved","rejected"]))
        self.assertEqual(sorted(results),[200,409])
        status, events=req(path+"/history")
        self.assertEqual(status,200)
        self.assertEqual([event["version"] for event in events],[2,3])
        self.assertEqual(events[0]["toStatus"],"submitted")
        self.assertIn(events[1]["toStatus"],["approved","rejected"])
        self.assertEqual(req(path+"/status","PATCH",{"target":"submitted","version":3})[0],409)

if __name__=="__main__":unittest.main()
