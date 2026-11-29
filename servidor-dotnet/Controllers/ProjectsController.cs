using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InnovationHub.Api.Data;
using InnovationHub.Api.Models;
using InnovationHub.Api.DTOs;
using InnovationHub.Api.Services;
using System.Globalization;
using System.Text.RegularExpressions;

namespace InnovationHub.Api.Controllers;

[ApiController]
[Route("api/projects")]
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuthService _auth;
    private static readonly string[] Statuses = { "planificacion", "activo", "finalizado" };
    public ProjectsController(AppDbContext db, AuthService auth) { _db = db; _auth = auth; }
    private Task<User?> CurrentUser()
    {
        var h = Request.Headers.Authorization.ToString();
        return _auth.Authenticate(h.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? h[7..].Trim() : null);
    }
    private IActionResult Error(int status, string code, string message) => StatusCode(status, new { error = new { code, message, details = Array.Empty<object>() } });
    private static bool LengthValid(string? s, int min, int max) => (s?.Trim().Length ?? 0) >= min && (s?.Trim().Length ?? 0) <= max;
    private static bool Valid(ProjectDto d) => LengthValid(d.Name,3,120) && LengthValid(d.Description,20,2000) && LengthValid(d.Objective,10,500)
        && (d.Status == null || Statuses.Contains(d.Status))
        && DateTime.TryParseExact(d.StartDate,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _)
        && (d.RepositoryUrl?.Trim().Length ?? 0) <= 200
        && (string.IsNullOrWhiteSpace(d.RepositoryUrl) || Regex.IsMatch(d.RepositoryUrl.Trim(), @"^https://github\.com/[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+/?$"));
    private static void Apply(Project p, ProjectDto d)
    {
        p.Name=d.Name!.Trim(); p.Description=d.Description!.Trim(); p.Objective=d.Objective!.Trim();
        p.StartDate=DateTime.ParseExact(d.StartDate!,"yyyy-MM-dd",CultureInfo.InvariantCulture);
        p.Status=d.Status ?? p.Status; p.RepositoryUrl=d.RepositoryUrl?.Trim() ?? ""; p.UpdatedAt=DateTime.UtcNow;
    }
    private IQueryable<Project> Visible(string uid) => _db.Projects.Include(p=>p.Initiative).Include(p=>p.Owner).Where(p=>
        p.OwnerId==uid || (!p.Initiative.Archived && (p.Initiative.Visibility=="publica" || p.Initiative.Visibility=="institucional" || _db.TeamMembers.Any(m=>m.InitiativeId==p.InitiativeId && m.UserId==uid))));
    private async Task<object> Serialize(Project p,string uid,bool detail)
    {
        var members=await _db.TeamMembers.Where(m=>m.InitiativeId==p.InitiativeId).Select(m=>new {m.UserId,name=m.User.Name,m.Role,m.JoinedAt}).ToListAsync();
        var result=new Dictionary<string,object?> {
            ["id"]=p.Id,["initiative"]=new {id=p.InitiativeId,title=p.Initiative.Title},["owner"]=new {id=p.OwnerId,name=p.Owner.Name},
            ["name"]=p.Name,["description"]=p.Description,["objective"]=p.Objective,["startDate"]=p.StartDate.ToString("yyyy-MM-dd"),
            ["status"]=p.Status,["repositoryUrl"]=p.RepositoryUrl,["memberCount"]=members.Count,["archived"]=p.Archived,["isOwner"]=p.OwnerId==uid,["createdAt"]=p.CreatedAt,["updatedAt"]=p.UpdatedAt};
        if(detail) result["members"]=members;
        return result;
    }
    [HttpPost]
    public async Task<IActionResult> Create(ProjectDto dto)
    {
        var user=await CurrentUser(); if(user==null) return Error(401,"UNAUTHORIZED","Debes iniciar sesion.");
        if(!Valid(dto)||string.IsNullOrWhiteSpace(dto.InitiativeId)) return Error(400,"VALIDATION_ERROR","Revisa los datos del proyecto.");
        await using var tx=await _db.Database.BeginTransactionAsync();
        var ini=await _db.Initiatives.FindAsync(dto.InitiativeId);
        if(ini==null) return Error(404,"NOT_FOUND","La iniciativa no existe.");
        if(ini.OwnerId!=user.Id) return Error(403,"FORBIDDEN","Solo el propietario puede convertir la iniciativa.");
        if(ini.Archived) return Error(409,"INITIATIVE_ARCHIVED","La iniciativa esta archivada.");
        if(await _db.Projects.AnyAsync(p=>p.InitiativeId==ini.Id)) return Error(409,"PROJECT_EXISTS","La iniciativa ya fue convertida.");
        if(!await _db.TeamMembers.AnyAsync(m=>m.InitiativeId==ini.Id && m.UserId!=user.Id)) return Error(409,"RN09_NOT_ENOUGH_MEMBERS","Se necesita al menos un miembro adicional.");
        var project=new Project {InitiativeId=ini.Id,OwnerId=user.Id,Initiative=ini,Owner=user};
        Apply(project,dto); _db.Projects.Add(project); ini.Status="en-progreso"; ini.UpdatedAt=DateTime.UtcNow;
        try { await _db.SaveChangesAsync(); }
        catch(DbUpdateException ex) when(ex.InnerException is Microsoft.Data.Sqlite.SqliteException se && se.SqliteExtendedErrorCode==2067) { return Error(409,"PROJECT_EXISTS","La iniciativa ya fue convertida."); }
        await tx.CommitAsync(); return StatusCode(201,await Serialize(project,user.Id,true));
    }
    [HttpGet]
    public async Task<IActionResult> List(string? status,string? owner,string? category,string? skill,string? q,bool archived=false,int page=1,int size=9)
    {
        var user=await CurrentUser(); if(user==null) return Error(401,"UNAUTHORIZED","Debes iniciar sesion.");
        if(status!=null&&!Statuses.Contains(status)) return Error(400,"VALIDATION_ERROR","Estado no valido.");
        page=Math.Clamp(page,1,1000000); size=Math.Clamp(size,1,50);
        var query=Visible(user.Id).Where(p=>archived ? p.Archived && p.OwnerId==user.Id : !p.Archived);
        if(owner=="me") query=query.Where(p=>p.OwnerId==user.Id); else if(!string.IsNullOrWhiteSpace(owner)) query=query.Where(p=>p.OwnerId==owner);
        if(!string.IsNullOrWhiteSpace(status)) query=query.Where(p=>p.Status==status);
        if(!string.IsNullOrWhiteSpace(category)) query=query.Where(p=>p.Initiative.Category==category);
        if(!string.IsNullOrWhiteSpace(skill)) {var term=skill.Trim().ToLowerInvariant(); query=query.Where(p=>_db.InitiativeSkills.Any(s=>s.InitiativeId==p.InitiativeId && s.Skill.Name.ToLower()==term));}
        if(!string.IsNullOrWhiteSpace(q)) {var term=q.Trim().ToLowerInvariant(); query=query.Where(p=>p.Name.ToLower().Contains(term)||p.Objective.ToLower().Contains(term)||p.Description.ToLower().Contains(term));}
        var total=await query.CountAsync(); var items=await query.OrderByDescending(p=>p.CreatedAt).ThenBy(p=>p.Id).Skip((page-1)*size).Take(size).ToListAsync();
        var data=new List<object>(); foreach(var p in items) data.Add(await Serialize(p,user.Id,false));
        return Ok(new {data,page,size,total,totalPages=Math.Max(1,(int)Math.Ceiling((double)total/size))});
    }
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var user=await CurrentUser(); if(user==null) return Error(401,"UNAUTHORIZED","Debes iniciar sesion.");
        var p=await Visible(user.Id).FirstOrDefaultAsync(p=>p.Id==id&&(!p.Archived||p.OwnerId==user.Id));
        if(p==null) return Error(404,"NOT_FOUND","El proyecto no existe."); return Ok(await Serialize(p,user.Id,true));
    }
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id,ProjectDto dto)
    {
        var user=await CurrentUser(); if(user==null) return Error(401,"UNAUTHORIZED","Debes iniciar sesion.");
        var p=await Visible(user.Id).FirstOrDefaultAsync(p=>p.Id==id&&(!p.Archived||p.OwnerId==user.Id));
        if(p==null) return Error(404,"NOT_FOUND","El proyecto no existe.");
        if(p.OwnerId!=user.Id) return Error(403,"FORBIDDEN","Solo el propietario puede editar.");
        if(p.Archived) return Error(409,"PROJECT_ARCHIVED","El proyecto esta archivado.");
        if(!Valid(dto)||(dto.InitiativeId!=null&&dto.InitiativeId!=p.InitiativeId)) return Error(400,"VALIDATION_ERROR","Revisa los datos del proyecto.");
        Apply(p,dto); await _db.SaveChangesAsync(); return Ok(await Serialize(p,user.Id,true));
    }
    [HttpDelete("{id}")]
    public async Task<IActionResult> Archive(string id)
    {
        var user=await CurrentUser(); if(user==null) return Error(401,"UNAUTHORIZED","Debes iniciar sesion.");
        var p=await Visible(user.Id).FirstOrDefaultAsync(p=>p.Id==id&&(!p.Archived||p.OwnerId==user.Id));
        if(p==null) return Error(404,"NOT_FOUND","El proyecto no existe.");
        if(p.OwnerId!=user.Id) return Error(403,"FORBIDDEN","Solo el propietario puede archivar.");
        p.Archived=true; p.UpdatedAt=DateTime.UtcNow; await _db.SaveChangesAsync(); return NoContent();
    }
}
