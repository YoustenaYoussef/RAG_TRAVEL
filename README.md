# ✈️ Safarni AI Chatbot | المرشد السياحي الذكي (سفارني)

![Safarni AI Banner](https://img.shields.io/badge/Safarni%20AI-Smart%20Travel%20Assistant-6C5CE7?style=for-the-badge)
![Angular](https://img.shields.io/badge/Angular-21.2-DD0031?style=for-the-badge&logo=angular)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC292B?style=for-the-badge&logo=microsoftsqlserver)
![Qdrant](https://img.shields.io/badge/Qdrant-Vector%20DB-DC2626?style=for-the-badge&logo=qdrant)
![Groq](https://img.shields.io/badge/Groq-Llama%203.1%208B-F97316?style=for-the-badge)

**سفارني (Safarni AI)** هو تطبيق شات بوت ذكي متخصص في مجال السياحة والسفر، يعتمد على تقنية **RAG (Retrieval-Augmented Generation)** لتقديم إجابات فائقة السرعة والدقة **باللغة العربية حنصرًا** وبناءً **فقط وحصريًا على البيانات المخزنة في قاعدة البيانات**.

---

## 🌟 أبرز المميزات (Key Features)

- 🇸🇦 **الالتزام باللغة العربية (Arabic-First)**: جميع الإجابات والردود تصدر باللغة العربية بأسلوب سلس ومحترف.
- 🎯 **تقييد صارم بالبيانات (Zero Hallucination & Strict Grounding)**: يتم إجبار نموذج الذكاء الاصطناعي على عدم استخدام أي معلومات من تدريبه الخارجي، والاعتماد فقط على بيانات المشروع المخزنة في قاعدة البيانات.
- ⚡ **استجابة فائقة السرعة (< 1 ثانية)**: تم تحسين النظام باستخدام نموذج `llama-3.1-8b-instant` عبر Groq ليجيب خلال أجزاء من الثانية.
- 🔄 **نظام احتياطي مزدوج (Hybrid RAG + SQL Fallback)**:
  - يعمل مع **Qdrant Vector DB** للبحث الدلالي (Semantic Search).
  - في حال توقف Qdrant، ينتقل السيرفر تلقائيًا للبحث المباشر في **SQL Server** بدون أي توقف في الخدمة.
- 🛡️ **حظر فوري للأسئلة الخارجية (Instant Refusal)**: عند عدم وجود داتا مطابقة في قاعدة البيانات، يتوقف السيرفر فوراً عن الاتصال بـ LLM ويرد بالعبارة المحددة: `"عفواً، لا يمكنني العثور على هذه المعلومات في قاعدة المعرفة الخاصة بي."`.
- 🌐 **داتا دولية ثنائية اللغة (Bilingual International Data)**: تحتوي الداتابيز على معلومات شاملة ثنائية اللغة (عربي + إنجليزي) لأشهر الوجهات العالمية (باريس، دبي، طوكيو، روما، إسطنبول، لندن، كوالالمبور).
- 🎨 **واجهة عصرية (Modern Angular UI)**: واجهة مستخدم مظلمة عصرية (Glassmorphism Dark Mode) مع حفظ سجل المحادثات وتوليد العناوين تلقائيًا.

---

## 🏗️ البنية الهندسية للنظام (Architecture)

```mermaid
graph TD
    User([المستخدم / Angular Frontend]) -->|HTTP POST /api/chat/send| API[.NET 10 Web API]
    API --> Command[SendMessageCommandHandler]
    
    subgraph Knowledge Retrieval Pipeline
        Command -->|1. Check Health| QdrantCheck{Qdrant Vector DB Running?}
        QdrantCheck -- Yes --> QdrantSearch[Vector Search via Qdrant & SmartComponents]
        QdrantCheck -- No / Empty --> SqlSearch[Direct SQL Server Search via EF Core]
    end

    SqlSearch --> ContextCheck{Context Chunks Found?}
    QdrantSearch --> ContextCheck

    ContextCheck -- No Context --> InstantRefusal[Instant Refusal Response 0ms]
    ContextCheck -- Context Available --> PromptBuilder[Build Strict Arabic System Prompt]
    
    PromptBuilder --> Groq[Groq Cloud LLM API - Llama 3.1 8B Instant]
    Groq --> SaveMsg[Save Messages & Title to SQL Server]
    InstantRefusal --> SaveMsg
    SaveMsg --> User
```

---

## 🛠️ التقنيات المستخدمة (Tech Stack)

### Backend (.NET 10 Web API)
- **Framework**: .NET 10.0 (C#)
- **Architecture**: Clean Architecture (Domain, Application, Infrastructure, API)
- **Design Patterns**: CQRS with **MediatR**, Repository & Unit of Work Pattern
- **ORM & DB**: Entity Framework Core 10, SQL Server (`SafarniChatDb`)
- **Validation**: FluentValidation
- **Vector Search & RAG**: `SmartComponents.LocalEmbeddings` (384-dim), Qdrant Vector DB (`safarni_knowledge`)
- **LLM Provider**: Groq API (`llama-3.1-8b-instant`)

### Frontend (Angular 21)
- **Framework**: Angular 21 (Standalone Components)
- **Styling**: Vanilla CSS3 with Custom Tokens, Modern Dark Palette, Glassmorphism, Micro-animations
- **HTTP Client**: RxJS & Angular HttpClient API

---

## 📊 هيكل قاعدة البيانات (Database Entities)

تتكون قاعدة البيانات `SafarniChatDb` من الجداول الرئيسية التالية:

| الكيان (Entity) | الوصف (Description) |
| :--- | :--- |
| **City** | المدن السياحية (مثل: باريس، دبي، طوكيو، روما، إسطنبول). |
| **Hotel** | الفنادق وتقييماتها وعناوينها (مثل: الريتز باريس، برج العرب، قصر تشيران). |
| **Restaurant** | المطاعم وأنواع المأكولات (مثل: لو جول فيرن، زوما، الفنار، نصرت). |
| **Attraction** | المعالم السياحية وأسعار التذاكر (مثل: برج إيفل، برج خليفة، الكولوسيوم). |
| **VisaInfo** | متطلبات وشروط ورسوم الفيزا والتأشيرات (مثل: الشنغن، دبي، اليابان). |
| **Destination** | الوجهات السياحية وأفضل أوقات الزيارة (مثل: الريفييرا الفرنسية، بالي). |
| **Conversation** | المحادثات وعناوينها المرتبطة بكل مستخدم. |
| **ConversationMessage** | سجل الرسائل (User / Assistant) وتواريخها. |

---

## 🚀 طريقة التشغيل والتركيب (Setup & Execution)

### المتطلبات المسبقة (Prerequisites)
- **.NET 10.0 SDK** مثبت على الجهاز.
- **Node.js (v18+)** و **npm**.
- **SQL Server / LocalDB** يعمل على الجهاز.
- (اختياري) **Qdrant Vector DB** يعمل على `http://localhost:6333`.

---

### 1️⃣ تشغيل الواجهة الخلفية (Backend)

```bash
# الانتقال لمجلد الـ backend
cd backend

# استرجاع الحزم وبناء المشروع
dotnet build

# تشغيل الـ Backend Server (سيقوم تلقائياً بإنشاء وبذر الداتابيز)
dotnet run
```
> يعمل الـ Backend تلقائياً على الرابط المحلي `http://localhost:5298` (أو الرابط المعين في `launchSettings.json`).

---

### 2️⃣ تشغيل الواجهة الأمامية (Frontend)

```bash
# الانتقال لمجلد الـ frontend
cd frontend

# تثبيت الحزم
npm install

# تشغيل السيرفر المحترفي للواجهة
npm start
```
> تفتح الواجهة على الرابط: `http://localhost:4200/`

---

## ⚙️ إعدادات المشروع (`appsettings.json`)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=SafarniChatDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  },
  "RAG": {
    "QdrantUrl": "http://localhost:6333",
    "QdrantCollectionName": "safarni_knowledge",
    "OpenAIEmbeddingModel": "local-384",
    "ChunkSize": 800,
    "ChunkOverlap": 150,
    "TopK": 5
  },
  "Groq": {
    "ApiKey": "YOUR_GROQ_API_KEY",
    "Model": "llama-3.1-8b-instant",
    "Temperature": 0.5,
    "MaxTokens": 500,
    "TimeoutSeconds": 30
  }
}
```

---

## 🧪 أمثلة للاختبار (Testing Examples)

### ✅ أسئلة يجيب عليها الشات بوت من الداتابيز:
- *"أخبرني عن برج خليفة في دبي وكم سعر تذكرة الدخول؟"*
- *"ما هي الأوراق والشروط المطلوبة للحصول على تأشيرة الشنغن الأوروبية؟"*
- *"اقترح لي فندقاً فاخراً في باريس؟"*
- *"أين يقع مطعم لو جول فيرن داخل برج إيفل؟"*

### ❌ أسئلة سيرفض الإجابة عليها (غير مخزنة في الداتابيز):
- *"أخبرني عن أهرامات الجيزة؟"* *(يرفض لأن الداتابيز الحالية سياحة دولية فقط)*
- *"ما هي أفضل الفنادق في نيويورك؟"*
- *"كيف أكتب كود برمجي بلغة C#؟"*

**الرد عند الرفض:**
> `"عفواً، لا يمكنني العثور على هذه المعلومات في قاعدة المعرفة الخاصة بي."`

---

## 📜 الترخيص (License)
هذا المشروع مخصص للأغراض التعليمية والتطويرية الخاصة بمشروع الذكاء الاصطناعي والمرشد السياحي (Safarni Chatbot).
