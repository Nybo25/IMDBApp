using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Text.Json;

namespace IMDBApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class IMDBController : ControllerBase
    {
        private readonly IConfiguration _config;
        public IMDBController(IConfiguration config) => _config = config;
        private SqlConnection Conn() => new SqlConnection(_config.GetConnectionString("IMDB"));

        //  GET: /api/imdb/movies?q=Matrix
        [HttpGet("movies")]
        public IActionResult GetMovies(string q = "")
        {
            try
            {
                using var conn = Conn();
                conn.Open();
                var cmd = new SqlCommand(@"
                    SELECT TOP 20 
                        t.tconst, 
                        t.primaryTitle, 
                        t.startYear,
                        ISNULL(
                            STUFF((
                                SELECT ', ' + g.Name
                                FROM dbo.TitleGenre tg2
                                JOIN dbo.Genres g ON tg2.GenreId = g.GenreId
                                WHERE tg2.tconst = t.tconst
                                FOR XML PATH(''), TYPE
                            ).value('.', 'NVARCHAR(MAX)'), 1, 2, ''), ''
                        ) AS genres
                    FROM dbo.Titles t
                    WHERE t.primaryTitle LIKE @q
                    ORDER BY t.primaryTitle", conn);
                cmd.Parameters.AddWithValue("@q", $"%{q}%");

                using var r = cmd.ExecuteReader();
                var list = new List<object>();
                while (r.Read())
                {
                    list.Add(new
                    {
                        tconst = r["tconst"],
                        primaryTitle = r["primaryTitle"],
                        startYear = r["startYear"],
                        genres = r["genres"]
                    });
                }
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
       
        //  GET: /api/imdb/persons?q=Tom
        [HttpGet("persons")]
        public IActionResult GetPersons(string q = "")
        {
            try
            {
                using var conn = Conn();
                conn.Open();
                var cmd = new SqlCommand(@"
                    SELECT TOP 20 nconst, primaryName, 
                    ISNULL(professions, '') AS professions
                    FROM dbo.vSearchPersons
                    WHERE primaryName LIKE @q
                    ORDER BY primaryName", conn);
                cmd.Parameters.AddWithValue("@q", $"%{q}%");

                using var r = cmd.ExecuteReader();
                var list = new List<object>();
                while (r.Read())
                {
                    list.Add(new
                    {
                        nconst = r["nconst"],
                        primaryName = r["primaryName"],
                        professions = r["professions"]
                    });
                }
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        //  POST: /api/imdb/addmovie
        [HttpPost("addmovie")]
        public IActionResult AddMovie([FromBody] JsonDocument body)
        {
            try
            {
                var root = body.RootElement;
                using var conn = Conn();
                conn.Open();
                var cmd = new SqlCommand(@"
                    INSERT INTO dbo.Titles (tconst, primaryTitle, titleType, isAdult, startYear, runtimeMinutes)
                    VALUES (@tconst, @title, @type, 0, @year, @runtime)", conn);
                cmd.Parameters.AddWithValue("@tconst", root.GetProperty("tconst").GetString());
                cmd.Parameters.AddWithValue("@title", root.GetProperty("title").GetString());
                cmd.Parameters.AddWithValue("@type", root.GetProperty("type").GetString());
                cmd.Parameters.AddWithValue("@year", root.GetProperty("year").GetInt32());
                cmd.Parameters.AddWithValue("@runtime", root.GetProperty("runtime").GetInt32());
                cmd.ExecuteNonQuery();
                return Ok(new[] { new { message = "✅ Film tilføjet" } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        //  POST: /api/imdb/addperson
        [HttpPost("addperson")]
        public IActionResult AddPerson([FromBody] JsonDocument body)
        {
            try
            {
                var root = body.RootElement;
                using var conn = Conn();
                conn.Open();
                var cmd = new SqlCommand(@"
                    INSERT INTO dbo.Persons (nconst, primaryName, birthYear)
                    VALUES (@nconst, @name, @birth)", conn);
                cmd.Parameters.AddWithValue("@nconst", root.GetProperty("nconst").GetString());
                cmd.Parameters.AddWithValue("@name", root.GetProperty("name").GetString());
                cmd.Parameters.AddWithValue("@birth", root.GetProperty("birth").GetInt32());
                cmd.ExecuteNonQuery();
                return Ok(new[] { new { message = "✅ Person tilføjet" } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        //  PUT: /api/imdb/updatemovie/{tconst}
        [HttpPut("updatemovie/{tconst}")]
        public IActionResult UpdateMovie(string tconst, [FromBody] JsonDocument body)
        {
            try
            {
                var root = body.RootElement;
                using var conn = Conn();
                conn.Open();
                var cmd = new SqlCommand(@"
                    UPDATE dbo.Titles
                    SET primaryTitle = @title, startYear = @year, runtimeMinutes = @runtime
                    WHERE tconst = @tconst", conn);
                cmd.Parameters.AddWithValue("@title", root.GetProperty("title").GetString());
                cmd.Parameters.AddWithValue("@year", root.GetProperty("year").GetInt32());
                cmd.Parameters.AddWithValue("@runtime", root.GetProperty("runtime").GetInt32());
                cmd.Parameters.AddWithValue("@tconst", tconst);
                var rows = cmd.ExecuteNonQuery();
                return Ok(new[] { new { message = $"{rows} row(s) updated" } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        //  DELETE: /api/imdb/deletemovie/{tconst}
        [HttpDelete("deletemovie/{tconst}")]
        public IActionResult DeleteMovie(string tconst)
        {
            try
            {
                using var conn = Conn();
                conn.Open();
                var cmd = new SqlCommand("DELETE FROM dbo.Titles WHERE tconst = @tconst", conn);
                cmd.Parameters.AddWithValue("@tconst", tconst);
                var rows = cmd.ExecuteNonQuery();
                return Ok(new[] { new { message = $"{rows} row(s) deleted" } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        //  PUT: /api/imdb/updateperson/{nconst}
        [HttpPut("updateperson/{nconst}")]
        public IActionResult UpdatePerson(string nconst, [FromBody] JsonDocument body)
        {
            try
            {
                var root = body.RootElement;
                using var conn = Conn();
                conn.Open();
                var cmd = new SqlCommand(@"
                    UPDATE dbo.Persons
                    SET primaryName = @name, birthYear = @birth
                    WHERE nconst = @nconst", conn);
                cmd.Parameters.AddWithValue("@name", root.GetProperty("name").GetString());
                cmd.Parameters.AddWithValue("@birth", root.GetProperty("birth").GetInt32());
                cmd.Parameters.AddWithValue("@nconst", nconst);
                var rows = cmd.ExecuteNonQuery();
                return Ok(new[] { new { message = $"{rows} row(s) updated" } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        //  DELETE: /api/imdb/deleteperson/{nconst}
        [HttpDelete("deleteperson/{nconst}")]
        public IActionResult DeletePerson(string nconst)
        {
            try
            {
                using var conn = Conn();
                conn.Open();
                var cmd = new SqlCommand("DELETE FROM dbo.Persons WHERE nconst = @nconst", conn);
                cmd.Parameters.AddWithValue("@nconst", nconst);
                var rows = cmd.ExecuteNonQuery();
                return Ok(new[] { new { message = $"{rows} row(s) deleted" } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}




