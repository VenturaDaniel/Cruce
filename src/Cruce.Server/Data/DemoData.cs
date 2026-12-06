using Cruce.Server.Features;
using Microsoft.EntityFrameworkCore;

namespace Cruce.Server.Data;

// Explicit development-only command. It never provides an alternative login mechanism.
public static class DemoData
{
    public static async Task SeedAsync(CruceDb db, IConfiguration config)
    {
        var domain = config["Auth0:Domain"];
        if (domain != "dev-psb3jg4bfdfxfpjl.us.auth0.com") throw new InvalidOperationException("Solo se admite el tenant de desarrollo.");
        var issuer = "https://" + domain + "/";
        var admin = await db.Members.SingleOrDefaultAsync(m => m.Issuer == issuer && m.Subject == config["Bootstrap:AdminSubject"])
            ?? throw new InvalidOperationException("El administrador debe iniciar sesión antes de cargar la demostración.");
        if (!await db.MemberRoles.AnyAsync(r => r.MemberId == admin.Id && r.RoleCode == "admin"))
            throw new InvalidOperationException("La cuenta inicial debe tener el rol administrador.");
        string[] keys = ["pr1", "pr2", "pr3", "periodista1", "periodista2", "periodista3"];
        foreach (var key in keys) if (string.IsNullOrWhiteSpace(config[$"DemoUsers:{key}:Subject"]))
            throw new InvalidOperationException("Crea primero las seis cuentas reales de Auth0 con Create-DemoUsers.ps1.");
        string[] names = ["Lucía Torres · Demo", "Mateo Salazar · Demo", "Valeria Ríos · Demo", "Camila Vega · Demo", "Diego Paredes · Demo", "Sofía Mendoza · Demo"];
        string[] organizations = ["Nexo Tecnología · Demo", "Círculo Cultural · Demo", "Horizonte Sostenible · Demo", "Radar Digital · Demo", "Cuaderno Cultural · Demo", "Pulso Ambiental · Demo"];
        string[] topics = ["TI", "Cultura", "Sostenibilidad"];
        var members = new List<Member>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(842733)");
        for (var i = 0; i < keys.Length; i++)
        {
            var subject = config[$"DemoUsers:{keys[i]}:Subject"]!;
            var member = await db.Members.SingleOrDefaultAsync(m => m.Issuer == issuer && m.Subject == subject);
            if (member is null)
            {
                member = new Member { Issuer = issuer, Subject = subject, Name = names[i], ProfessionalRole = i < 3 ? "pr" : "journalist",
                    Organization = organizations[i], JobTitle = i < 3 ? "Responsable de comunicación" : "Periodista",
                    Specialties = topics[i % 3], Location = "Lima, Perú", Contact = config[$"DemoUsers:{keys[i]}:Email"]!,
                    Verification = "pending", VerificationNote = "Perfil ficticio de demostración." };
                db.Members.Add(member);
                db.MemberRoles.Add(new MemberRole { MemberId = member.Id, RoleCode = member.ProfessionalRole });
            }
            members.Add(member);
        }
        await db.SaveChangesAsync();
        string[] titles = ["[Demo] IA responsable: una especialista disponible para entrevistas", "[Demo] La nueva escena cultural de Lima abre sus puertas", "[Demo] Agua y ciudad: datos para contar la sostenibilidad", "[Demo] Busco especialista en inteligencia artificial y empleo", "[Demo] Busco voces sobre el acceso a la cultura en Lima", "[Demo] Busco fuentes sobre el futuro del agua urbana"];
        string[] descriptions = [
            "Contenido ficticio para probar CRUCE. Ofrecemos una entrevista con una especialista en inteligencia artificial responsable, privacidad y transformación digital. Puede aportar ejemplos de adopción en pequeñas empresas.",
            "Contenido ficticio para probar CRUCE. Presentamos una agenda de espacios culturales independientes y voceros disponibles para conversar sobre nuevos públicos, creación local y acceso al arte.",
            "Contenido ficticio para probar CRUCE. Disponemos de especialistas y un conjunto de datos de ejemplo sobre consumo de agua, resiliencia urbana y prácticas sostenibles en la ciudad.",
            "Contenido ficticio para probar CRUCE. Preparo un reportaje sobre cómo la inteligencia artificial está cambiando el trabajo. Busco una fuente que pueda explicar oportunidades, riesgos y formación de habilidades.",
            "Contenido ficticio para probar CRUCE. Estoy preparando una historia sobre espacios culturales independientes y las barreras de acceso del público. Busco testimonios y contexto del sector.",
            "Contenido ficticio para probar CRUCE. Investigo soluciones para un uso responsable del agua en Lima. Necesito fuentes con experiencia en sostenibilidad, gestión hídrica o educación ambiental." ];
        var posts = new List<Publication>();
        for (var i = 0; i < members.Count; i++)
        {
            var member = members[i];
            var post = await db.Publications.SingleOrDefaultAsync(p => p.AuthorId == member.Id && p.Title == titles[i]);
            if (post is null)
            {
                var categoryName = i % 3 == 0 ? "Tecnología" : i % 3 == 1 ? "Cultura" : "Ciencia";
                var category = await db.Categories.SingleAsync(c => c.Name == categoryName);
                post = new Publication { AuthorId = member.Id, Kind = i < 3 ? "opportunity" : "request", Title = titles[i],
                    Type = i < 3 ? "Entrevista" : "Vocero o especialista", Summary = descriptions[i][..Math.Min(180, descriptions[i].Length)],
                    Description = descriptions[i], Offer = i < 3 ? "Entrevista, contexto y material de apoyo de demostración." : "Fuente con experiencia profesional en " + topics[i % 3] + ".",
                    Speaker = i < 3 ? "Vocería de demostración" : "", Location = "Lima, Perú", Section = topics[i % 3],
                    Modality = "Virtual", Deadline = DateTimeOffset.UtcNow.AddDays(30), CategoryId = category.Id,
                    Contact = config[$"DemoUsers:{keys[i]}:Email"]!, Status = "pending", Version = 2 };
                await Tags.SetAsync(post, "#" + topics[i % 3], db);
                db.Publications.Add(post);
                Administration.AddAudit(db, admin.Id, "demo.submitted", post.Id, "Ejemplo creado pendiente de revisión: " + titles[i]);
            }
            posts.Add(post);
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        Console.WriteLine("Seis perfiles y seis publicaciones de demostración preparados. Revisa y aprueba desde CRUCE antes de generar propuestas.");
    }

    public static async Task ProposalsAsync(CruceDb db, IConfiguration config)
    {
        if (config["Auth0:Domain"] != "dev-psb3jg4bfdfxfpjl.us.auth0.com") throw new InvalidOperationException("Solo desarrollo.");
        var issuer = "https://" + config["Auth0:Domain"] + "/";
        var count = 0;
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(842733)");
        var admin = await db.Members.SingleAsync(m => m.Issuer == issuer && m.Subject == config["Bootstrap:AdminSubject"]);
        for (var i = 1; i <= 3; i++)
        {
            var prSubject = config[$"DemoUsers:pr{i}:Subject"] ?? throw new InvalidOperationException("Falta identidad PR.");
            var journalistSubject = config[$"DemoUsers:periodista{i}:Subject"] ?? throw new InvalidOperationException("Falta identidad periodista.");
            var pr = await db.Members.SingleAsync(m => m.Issuer == issuer && m.Subject == prSubject);
            var journalist = await db.Members.SingleAsync(m => m.Issuer == issuer && m.Subject == journalistSubject);
            var request = await db.Publications.SingleAsync(p => p.AuthorId == journalist.Id && p.Kind == "request" && p.Title.StartsWith("[Demo]"));
            if (pr.Suspended || journalist.Suspended || request.Status != "active" || request.Deadline <= DateTimeOffset.UtcNow)
                throw new InvalidOperationException("Aprueba antes las solicitudes de demostración; los autores deben estar habilitados.");
            Access.Complete(pr);
            if (!await db.MemberRoles.AnyAsync(r => r.MemberId == pr.Id && db.RolePermissions.Any(p => p.RoleCode == r.RoleCode && p.PermissionCode == "requests.respond")))
                throw new InvalidOperationException("El PR debe tener permiso para responder.");
            if (await db.Proposals.AnyAsync(p => p.PublicationId == request.Id && p.AuthorId == pr.Id)) continue;
            db.Proposals.Add(new Proposal { PublicationId = request.Id, AuthorId = pr.Id,
                Offer = "[Demo] Fuente especializada en " + pr.Specialties,
                Justification = "La fuente propuesta puede aportar contexto y responder a la necesidad descrita en la solicitud. Datos ficticios para validar el recorrido PR → periodista.",
                Availability = "Entrevista virtual coordinada en horario de Lima.", Contact = pr.Contact });
            count++;
            Administration.AddAudit(db, admin.Id, "demo.proposal", request.Id, "Propuesta ficticia de " + pr.Name);
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        Console.WriteLine($"Propuestas de demostración creadas: {count}. Las existentes se conservan.");
    }
}
