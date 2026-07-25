using System;
using System.Linq;
using System.Threading.Tasks;
using ChatBotApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ChatBotApi.Infrastructure.Persistence;

public class ChatDbSeeder
{
    private readonly ChatDbContext _context;
    private readonly ILogger<ChatDbSeeder> _logger;

    public ChatDbSeeder(ChatDbContext context, ILogger<ChatDbSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        _logger.LogInformation("Checking database seeding status in chatbotDB...");

        try
        {
            // Always refresh if bilingual international data isn't seeded
            if (!await _context.Cities.AnyAsync(c => c.Name.Contains("باريس")))
            {
                _logger.LogInformation("Clearing existing data to populate bilingual international travel data...");
                _context.Hotels.RemoveRange(_context.Hotels);
                _context.Restaurants.RemoveRange(_context.Restaurants);
                _context.Attractions.RemoveRange(_context.Attractions);
                _context.VisaInfos.RemoveRange(_context.VisaInfos);
                _context.Destinations.RemoveRange(_context.Destinations);
                _context.Cities.RemoveRange(_context.Cities);
                await _context.SaveChangesAsync();
            }

            // Seed Cities
            if (!await _context.Cities.AnyAsync())
            {
                _logger.LogInformation("Seeding International Cities (Bilingual)...");
                _context.Cities.AddRange(
                    new City
                    {
                        Id = Guid.NewGuid(),
                        Name = "Paris / باريس",
                        Country = "France / فرنسا",
                        Description = "The capital of France, globally renowned for art, fashion, gastronomy, culture, historic monuments like the Eiffel Tower and Louvre Museum, and romantic Seine cruises. باريس عاصمة فرنسا المشهورة بالفن والموضة والأطعمة ومعالم مثل برج إيفل ومتحف اللوفر."
                    },
                    new City
                    {
                        Id = Guid.NewGuid(),
                        Name = "Dubai / دبي",
                        Country = "United Arab Emirates / الإمارات العربية المتحدة",
                        Description = "A futuristic global metropolis famous for luxury shopping, ultramodern architecture, skyscrapers like Burj Khalifa, desert safaris, and Palm Jumeirah. دبي مدينة سياحية عالمية معروفة بالتسوق والتطور المعماري وبرج خليفة ورحلات الصحراء والنخلة."
                    },
                    new City
                    {
                        Id = Guid.NewGuid(),
                        Name = "Tokyo / طوكيو",
                        Country = "Japan / اليابان",
                        Description = "The bustling Japanese capital blending futuristic neon skyscrapers, anime culture, high-speed bullet trains, and traditional historic Shinto shrines and temples. طوكيو عاصمة اليابان وتجمع بين التكنولوجيا والمعابد التاريخية والأنمي والقطارات السريعة."
                    },
                    new City
                    {
                        Id = Guid.NewGuid(),
                        Name = "Rome / روما",
                        Country = "Italy / إيطاليا",
                        Description = "The Eternal City and capital of Italy, famous for nearly 3,000 years of globally influential architecture, ancient Roman ruins like the Colosseum, Vatican City, and Italian food. روما عاصمة إيطاليا وتشتهر بالمعالم التاريخية العريقة مثل الكولوسيوم والفاتيكان والمطبخ الإيطالي."
                    },
                    new City
                    {
                        Id = Guid.NewGuid(),
                        Name = "Istanbul / إسطنبول",
                        Country = "Turkey / تركيا",
                        Description = "A vibrant transcontinental city straddling Europe and Asia across the Bosphorus Strait, known for Ottoman mosques, Hagia Sophia, colorful bazaars, and imperial history. إسطنبول مدينة ساحرة في تركيا تقع بين أوروبا وآسيا وتشتهر بآيا صوفيا والبوسفور والبازارات."
                    },
                    new City
                    {
                        Id = Guid.NewGuid(),
                        Name = "London / لندن",
                        Country = "United Kingdom / المملكة المتحدة",
                        Description = "The historic capital of the United Kingdom, renowned for Big Ben, Buckingham Palace, West End theater shows, world-class museums, and international culture. لندن عاصمة المملكة المتحدة وتشتهر بساعة بيغ بن وقصر باكنغهام والمتاحف."
                    },
                    new City
                    {
                        Id = Guid.NewGuid(),
                        Name = "Kuala Lumpur / كوالالمبور",
                        Country = "Malaysia / ماليزيا",
                        Description = "The capital of Malaysia, famous for the iconic twin Petronas Towers, street food markets, lush parks, and multicultural heritage. كوالالمبور عاصمة ماليزيا وتشتهر ببرجي بيتروناس التوأم والحدائق والأسواق."
                    }
                );
                await _context.SaveChangesAsync();
            }

            // Seed Hotels
            if (!await _context.Hotels.AnyAsync())
            {
                _logger.LogInformation("Seeding International Hotels (Bilingual)...");
                _context.Hotels.AddRange(
                    new Hotel
                    {
                        Id = Guid.NewGuid(),
                        Name = "The Ritz Paris / فندق الريتز باريس",
                        Description = "A historic 5-star luxury hotel in Place Vendôme, Paris, offering opulent Belle Époque rooms, Michelin-starred dining, and prestige. فندق فاخر 5 نجوم في باريس يقع في ميدان فاندوم ويقدم تجربة إقامة ملكية ومطاعم فاخرة.",
                        Address = "15 Place Vendôme, 75001 Paris",
                        Rating = 4.9,
                        City = "Paris / باريس",
                        Country = "France / فرنسا"
                    },
                    new Hotel
                    {
                        Id = Guid.NewGuid(),
                        Name = "Burj Al Arab Jumeirah / فندق برج العرب دبي",
                        Description = "An iconic 7-star sail-shaped luxury hotel built on an artificial island off Jumeirah Beach in Dubai, featuring suite accommodations and butler service. فندق برج العرب في دبي مصمم على شكل شراع 7 نجوم على جزيرة اصطناعية بشاطئ جميرا.",
                        Address = "Jumeirah Street, Dubai",
                        Rating = 4.9,
                        City = "Dubai / دبي",
                        Country = "United Arab Emirates / الإمارات"
                    },
                    new Hotel
                    {
                        Id = Guid.NewGuid(),
                        Name = "Aman Tokyo / فندق أمان طوكيو",
                        Description = "A serene high-rise luxury sanctuary occupying upper levels of Otemachi Tower in Tokyo, offering Japanese paper screens, stone baths, and Mount Fuji views. فندق فاخر في طوكيو يقع في أطراف برج أوتيماتشي ويتميز بلمسات يابانية وإطلالات على جبل فوجي.",
                        Address = "The Otemachi Tower, Tokyo",
                        Rating = 4.8,
                        City = "Tokyo / طوكيو",
                        Country = "Japan / اليابان"
                    },
                    new Hotel
                    {
                        Id = Guid.NewGuid(),
                        Name = "Hotel Eden Rome / فندق إيدن روما",
                        Description = "A refined 5-star luxury hotel near Spanish Steps in Rome, offering elegant Italian decor, rooftop spa, and panoramic vistas over Rome. فندق 5 نجوم في روما بالقرب من السلالم الإسبانية ويتميز بإطلالات بانورامية على روما.",
                        Address = "Via Ludovisi 49, Rome",
                        Rating = 4.8,
                        City = "Rome / روما",
                        Country = "Italy / إيطاليا"
                    },
                    new Hotel
                    {
                        Id = Guid.NewGuid(),
                        Name = "Ciragan Palace Kempinski Istanbul / فندق قصر تشيران كيمبنسكي إسطنبول",
                        Description = "A restored 19th-century Ottoman imperial palace directly on Bosphorus waterfront in Istanbul, featuring infinity pools and imperial suites. فندق في قصر عثماني عريق على مضيق البوسفور في إسطنبول بتركيا.",
                        Address = "Ciragan Caddesi No:32, Istanbul",
                        Rating = 4.8,
                        City = "Istanbul / إسطنبول",
                        Country = "Turkey / تركيا"
                    },
                    new Hotel
                    {
                        Id = Guid.NewGuid(),
                        Name = "The Savoy London / فندق سافوي لندن",
                        Description = "A world-renowned luxury hotel on Thames River in London, celebrated for Art Deco elegance, afternoon tea, and historic celebrity guests. فندق عريق فاخر في لندن على ضفاف نهر التايمز تشتهر بتقديم الشاي الإنجليزي والأناقة التاريخية.",
                        Address = "Strand, London",
                        Rating = 4.7,
                        City = "London / لندن",
                        Country = "United Kingdom / المملكة المتحدة"
                    }
                );
                await _context.SaveChangesAsync();
            }

            // Seed Restaurants
            if (!await _context.Restaurants.AnyAsync())
            {
                _logger.LogInformation("Seeding International Restaurants (Bilingual)...");
                _context.Restaurants.AddRange(
                    new Restaurant
                    {
                        Id = Guid.NewGuid(),
                        Name = "Le Jules Verne / مطعم لو جول فيرن",
                        Description = "A Michelin-starred gourmet French restaurant on the second floor of Eiffel Tower in Paris, offering modern French gastronomy and views. مطعم فرنسي فاخر حاصل على نجمة ميشلان يقع في الطابق الثاني داخل برج إيفل في باريس.",
                        CuisineType = "French Fine Dining / مطعم فرنسي فاخر",
                        Address = "Eiffel Tower 2nd Floor, Paris",
                        Rating = 4.7,
                        City = "Paris / باريس",
                        Country = "France / فرنسا"
                    },
                    new Restaurant
                    {
                        Id = Guid.NewGuid(),
                        Name = "Zuma Dubai / مطعم زوما دبي",
                        Description = "An award-winning contemporary Japanese restaurant located in Dubai DIFC, famous for sushi, robata grill, and black cod. مطعم ياباني فاخر ومعاصر في دبي بمركز دبي المالي العالمي يشتهر بالسوشي والسمك والمأكولات اليابانية.",
                        CuisineType = "Japanese / مطعم ياباني",
                        Address = "DIFC, Gate Village 06, Dubai",
                        Rating = 4.8,
                        City = "Dubai / دبي",
                        Country = "United Arab Emirates / الإمارات"
                    },
                    new Restaurant
                    {
                        Id = Guid.NewGuid(),
                        Name = "Al Fanar Restaurant / مطعم الفنار دبي",
                        Description = "An authentic traditional restaurant in Emirati vintage decor, serving Gulf dishes like Machboos, Harees, grilled seafood, and Arabic coffee. مطعم إماراتي تقليدي في دبي يقدم المأكولات الخليجية مثل المجبوس والهريس والأكلات البحرية والقهوة العربية.",
                        CuisineType = "Emirati / مطعم إماراتي خليجي",
                        Address = "Dubai Festival City Mall, Dubai",
                        Rating = 4.6,
                        City = "Dubai / دبي",
                        Country = "United Arab Emirates / الإمارات"
                    },
                    new Restaurant
                    {
                        Id = Guid.NewGuid(),
                        Name = "Sukiyabashi Jiro / مطعم سوكياباشي جيرو",
                        Description = "A legendary Michelin 3-star sushi restaurant in Ginza, Tokyo, offering an unforgettable omakase sushi experience. أشهر مطعم سوشي في طوكيو باليابان حاصل على 3 نجوم ميشلان ويقدم وجبة الأوماكاسي اليابانية.",
                        CuisineType = "Japanese / مطعم سوشي ياباني",
                        Address = "Ginza, Tokyo",
                        Rating = 4.9,
                        City = "Tokyo / طوكيو",
                        Country = "Japan / اليابان"
                    },
                    new Restaurant
                    {
                        Id = Guid.NewGuid(),
                        Name = "Da Enzo al 29 / مطعم دا إنزو روما",
                        Description = "A beloved Roman trattoria in Trastevere, Rome, serving traditional handmade Cacio e Pepe, Carbonara, and Tiramisu. مطعم إيطالي تقليدي في روما يشتهر بأطباق الباستا الإيطالية الأصلية مثل الكاتشيو إي بيب والتيراميسو.",
                        CuisineType = "Italian / مطعم إيطالي",
                        Address = "Via dei Vascellari 29, Rome",
                        Rating = 4.7,
                        City = "Rome / روما",
                        Country = "Italy / إيطاليا"
                    },
                    new Restaurant
                    {
                        Id = Guid.NewGuid(),
                        Name = "Nusr-Et Steakhouse / مطعم نصرت ستيك هاوس إسطنبول",
                        Description = "The flagship steakhouse founded by chef Salt Bae in Istanbul, serving premium charcoal-grilled steaks and Turkish meat. مطعم الستيك الشهير التابع للشيف نصرت (Salt Bae) في إسطنبول بتركيا يشتهر باللحوم المشوية المشوية على الفحم.",
                        CuisineType = "Steakhouse / مطعم لحوم ومشويات تركية",
                        Address = "Etiler, Istanbul",
                        Rating = 4.5,
                        City = "Istanbul / إسطنبول",
                        Country = "Turkey / تركيا"
                    }
                );
                await _context.SaveChangesAsync();
            }

            // Seed Attractions
            if (!await _context.Attractions.AnyAsync())
            {
                _logger.LogInformation("Seeding International Attractions (Bilingual)...");
                _context.Attractions.AddRange(
                    new Attraction
                    {
                        Id = Guid.NewGuid(),
                        Name = "Eiffel Tower / برج إيفل",
                        Description = "The world-famous wrought-iron lattice tower on Champ de Mars in Paris, constructed by Gustave Eiffel. Features observation decks. برج إيفل الحديدي الشهير في باريس فرنسا، من أشهر المعالم السياحية في العالم ويحتوي على منصات مراقبة إطلالات باريس.",
                        Location = "Champ de Mars, Paris",
                        EntryFee = 30.00m,
                        City = "Paris / باريس",
                        Country = "France / فرنسا"
                    },
                    new Attraction
                    {
                        Id = Guid.NewGuid(),
                        Name = "Louvre Museum / متحف اللوفر",
                        Description = "The world's largest art museum in Paris, housing Mona Lisa, Venus de Milo, and historical treasures. متحف اللوفر في باريس فرنسا وهو أكبر متحف فني في العالم ويضم لوحة المونا ليزا والآثار التاريخية.",
                        Location = "Rue de Rivoli, Paris",
                        EntryFee = 22.00m,
                        City = "Paris / باريس",
                        Country = "France / فرنسا"
                    },
                    new Attraction
                    {
                        Id = Guid.NewGuid(),
                        Name = "Burj Khalifa / برج خليفة",
                        Description = "The world's tallest building standing at 828 meters in Downtown Dubai, with high-speed elevators to observation decks. برج خليفة في دبي أطول برج في العالم بارتفاع 828 متراً ويحتوي على منصات مشاهدة بانورامية.",
                        Location = "Downtown Dubai, Dubai",
                        EntryFee = 48.00m,
                        City = "Dubai / دبي",
                        Country = "United Arab Emirates / الإمارات"
                    },
                    new Attraction
                    {
                        Id = Guid.NewGuid(),
                        Name = "Museum of the Future / متحف المستقبل",
                        Description = "An architectural ring-shaped marvel in Dubai with Arabic calligraphy, showcasing AI, space, and technology exhibits. متحف المستقبل في دبي بتصميم معماري رائع مزين بالخط العربي ويقدم معارض للذكاء الاصطناعي والتكنولوجيا.",
                        Location = "Sheikh Zayed Road, Dubai",
                        EntryFee = 40.00m,
                        City = "Dubai / دبي",
                        Country = "United Arab Emirates / الإمارات"
                    },
                    new Attraction
                    {
                        Id = Guid.NewGuid(),
                        Name = "Colosseum of Rome / الكولوسيوم روما",
                        Description = "The largest ancient amphitheatre built in 80 AD in Rome, Italy, hosting gladiatorial contests and history. مدرج الكولوسيوم التاريخي في روما إيطاليا وهو أكبر مدرج روماني أثري كان يستضيف صراعات المصارعين.",
                        Location = "Piazza del Colosseo, Rome",
                        EntryFee = 18.00m,
                        City = "Rome / روما",
                        Country = "Italy / إيطاليا"
                    },
                    new Attraction
                    {
                        Id = Guid.NewGuid(),
                        Name = "Hagia Sophia Mosque / جامع آيا صوفيا",
                        Description = "A historic architectural masterpiece in Istanbul, Turkey, built as Byzantine cathedral in 537 AD and converted to Ottoman mosque. جامع آيا صوفيا في إسطنبول بتركيا، صرح معماري وتاريخي عريق يضم قباباً وموزاييك بيزنطياً وعثمانياً.",
                        Location = "Sultan Ahmet, Istanbul",
                        EntryFee = 25.00m,
                        City = "Istanbul / إسطنبول",
                        Country = "Turkey / تركيا"
                    },
                    new Attraction
                    {
                        Id = Guid.NewGuid(),
                        Name = "Petronas Twin Towers / برجي بيتروناس التوأم",
                        Description = "The iconic twin skyscrapers in Kuala Lumpur, Malaysia, connected by a skybridge on the 41st floor. برجا بيتروناس التوأم في كوالالمبور ماليزيا يبلغ ارتفاعهما 88 طابقاً ويرتبطان بجسر جوي.",
                        Location = "Kuala Lumpur City Centre, Kuala Lumpur",
                        EntryFee = 20.00m,
                        City = "Kuala Lumpur / كوالالمبور",
                        Country = "Malaysia / ماليزيا"
                    }
                );
                await _context.SaveChangesAsync();
            }

            // Seed VisaInfos
            if (!await _context.VisaInfos.AnyAsync())
            {
                _logger.LogInformation("Seeding International Visa Information (Bilingual)...");
                _context.VisaInfos.AddRange(
                    new VisaInfo
                    {
                        Id = Guid.NewGuid(),
                        Country = "Schengen Visa (Europe) / تأشيرة الشنغن الأوروبية",
                        Requirements = "Valid passport, Schengen insurance €30,000, flight reservation, hotel booking, bank statement, application form. تأشيرة الشنغن لدول أوروبا تتطلب جواز سفر ساري وتأمين صحي وحجز فندق وتذاكر وطيران وحساب بنكي. التكلفة 90 يورو والمدة 15 يوماً.",
                        ProcessingTime = "15 business days / 15 يوم عمل",
                        Fee = 90.00m
                    },
                    new VisaInfo
                    {
                        Id = Guid.NewGuid(),
                        Country = "UAE Tourist e-Visa (Dubai) / فيزا دبي الإمارات السياحية",
                        Requirements = "Passport copy, passport photo, confirmed flight ticket. Online application for 30 or 60 days entry. فيزا دبي السياحية الإلكترونية للإمارات تتطلب صورة الجواز وصورة شخصية وحجز طيران. التكلفة 95 دولار والمدة 3 أيام.",
                        ProcessingTime = "3 business days / 3 أيام عمل",
                        Fee = 95.00m
                    },
                    new VisaInfo
                    {
                        Id = Guid.NewGuid(),
                        Country = "Japan Tourist e-Visa / فيزا اليابان السياحية الإلكترونية",
                        Requirements = "Passport, photo, daily itinerary, hotel voucher, proof of income, online Japan eVisa form. تأشيرة اليابان السياحية الإلكترونية تتطلب الجواز وجدول الرحلة وحجز الفندق وتكلف 22 دولار والمدة 5 أيام.",
                        ProcessingTime = "5 business days / 5 أيام عمل",
                        Fee = 22.00m
                    },
                    new VisaInfo
                    {
                        Id = Guid.NewGuid(),
                        Country = "United Kingdom Visitor Visa / تأشيرة بريطانيا السياحية",
                        Requirements = "Passport, employment proof, 6 months bank statements, UK accommodation. تأشيرة الزيارة لبريطانيا والمملكة المتحدة تتطلب الجواز وكشف حساب 6 أشهر وإثبات السكن. التكلفة 130 دولار والمدة 3 أسابيع.",
                        ProcessingTime = "15 to 21 business days / من 15 إلى 21 يوم عمل",
                        Fee = 130.00m
                    },
                    new VisaInfo
                    {
                        Id = Guid.NewGuid(),
                        Country = "Turkey e-Visa / الفيزا الإلكترونية لتركيا",
                        Requirements = "Passport valid for 6 months, email, credit card. Instant online registration. الفيزا الإلكترونية لتركيا تصدر أونلاين فوراً وتتطلب جواز السفر وبطاقة الدفع الإلكتروني. التكلفة 50 دولار.",
                        ProcessingTime = "Instant / فورية خلال 24 ساعة",
                        Fee = 50.00m
                    }
                );
                await _context.SaveChangesAsync();
            }

            // Seed Destinations
            if (!await _context.Destinations.AnyAsync())
            {
                _logger.LogInformation("Seeding International Destinations (Bilingual)...");
                _context.Destinations.AddRange(
                    new Destination
                    {
                        Id = Guid.NewGuid(),
                        Name = "French Riviera (Côte d'Azur) / الريفييرا الفرنسية",
                        Country = "France / فرنسا",
                        Description = "The Mediterranean coast of France encompassing Nice, Cannes, Monaco, known for beaches and yachts. الريفييرا الفرنسية على ساحل البحر المتوسط في فرنسا وتضم نيس وكان وموناكو. أفضل وقت للزيارة من مايو إلى سبتمبر.",
                        BestTimeToVisit = "May to September / من مايو إلى سبتمبر"
                    },
                    new Destination
                    {
                        Id = Guid.NewGuid(),
                        Name = "Dubai Desert Reserve / محمية دبي الصحراوية",
                        Country = "United Arab Emirates / الإمارات",
                        Description = "A pristine desert sanctuary in Dubai offering sunset safaris, camel riding, ballooning, and Bedouin camps. محمية دبي الصحراوية في الإمارات لرحلات السفاري الصحراوية وركوب الجمال والتخييم البدوي. أفضل وقت من نوفمبر إلى مارس.",
                        BestTimeToVisit = "November to March / من نوفمبر إلى مارس"
                    },
                    new Destination
                    {
                        Id = Guid.NewGuid(),
                        Name = "Mount Fuji / جبل فوجي اليابان",
                        Country = "Japan / اليابان",
                        Description = "Japan's iconic snow-capped volcano surrounded by lakes and cherry blossoms. جبل فوجي في اليابان يحيط به الخريف وأزهار الكرز والبحيرات الخمس. أفضل وقت للزيارة أبريل ومايو أو يوليو وأغسطس لتسلق الجبل.",
                        BestTimeToVisit = "April to May, July to September / أبريل ومايو، أو يوليو وسبتمبر"
                    },
                    new Destination
                    {
                        Id = Guid.NewGuid(),
                        Name = "Amalfi Coast / ساحل أمالفي إيطاليا",
                        Country = "Italy / إيطاليا",
                        Description = "A coast in Southern Italy featuring cliffside villages like Positano and Ravello. ساحل أمالفي في جنوب إيطاليا يتميز بالقرى الجبلية والجلوس على البحر. أفضل وقت من مايو إلى أكتوبر.",
                        BestTimeToVisit = "May to October / من مايو إلى أكتوبر"
                    },
                    new Destination
                    {
                        Id = Guid.NewGuid(),
                        Name = "Cappadocia / كابادوكيا تركيا",
                        Country = "Turkey / تركيا",
                        Description = "Fairytale landscape in central Turkey famous for rock formations, cave hotels, and hot air balloons. منطقة كابادوكيا في تركيا المشهورة بالمنطاد الهوائي والفنادق الكهفية والتكوينات الصخرية. أفضل وقت من أبريل إلى يونيو.",
                        BestTimeToVisit = "April to June, September to November / من أبريل إلى يونيو، ومن سبتمبر إلى نوفمبر"
                    },
                    new Destination
                    {
                        Id = Guid.NewGuid(),
                        Name = "Bali Island / جزيرة بالي إندونيسيا",
                        Country = "Indonesia / إندونيسيا",
                        Description = "Tropical island in Indonesia known for rice terraces, temples, and beaches. جزيرة بالي في إندونيسيا وتشتهر بمزارع الأرز والشواطئ والمعابد الاستوائية. أفضل وقت من أبريل إلى أكتوبر.",
                        BestTimeToVisit = "April to October / من أبريل إلى أكتوبر"
                    }
                );
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation("Database seeding completed successfully with bilingual international data.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while seeding the database chatbotDB.");
        }
    }
}
