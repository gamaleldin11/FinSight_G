import os
import google.genai as genai

os.environ["GOOGLE_API_KEY"] = "AQ.Ab8RN6Kc2Kc8TUIxzgNag3YeQVRzvuMhB8oFQ1daGPd00E447g"
genai.configure(api_key=os.environ["GOOGLE_API_KEY"])

for m in genai.list_models():
    if 'generateContent' in m.supported_generation_methods:
        print(m.name)
