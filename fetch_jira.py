import requests
import json

JIRA_USER = 'ge.hazem@gmail.com'
JIRA_TOKEN = 'ATATT3xFfGF02OAS6WsRQ4n0s0a1wG-3GF5N2u_z43GzXEMldoeN43yBaFbaGGFyw92r_aTdFSNjZMmg81qz5HzKEN85zNdJgR-lDWYYmPz7mtllrPy_ePUv2Q_aPNbiTO3Y_Ef64WeImTn6KUQbcK9SHRO6FKwrEC-u5HuvLLpChve81bO9iVU=F2CB926B'
JIRA_AUTH = (JIRA_USER, JIRA_TOKEN)

url = 'https://itigradproj.atlassian.net/rest/api/3/search/jql?jql=summary~\"US-8.1\" OR summary~\"US-8.2\"&fields=summary,description'
r = requests.get(url, auth=JIRA_AUTH)
data = r.json()
for issue in data.get('issues', []):
    print(f\"Key: {issue['key']} - {issue['fields']['summary']}\")
    desc = issue['fields'].get('description')
    if desc:
        print(json.dumps(desc, indent=2))
