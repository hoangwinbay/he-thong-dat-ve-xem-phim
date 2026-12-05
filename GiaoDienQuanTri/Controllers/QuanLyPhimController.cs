using Microsoft.AspNetCore.Mvc;
using GiaoDienQuanTri.Models;
using GiaoDienQuanTri.Services;

namespace GiaoDienQuanTri.Controllers
{
    public class QuanLyPhimController : Controller
    {
        private readonly SoaGatewayClient _gateway;
        private readonly IWebHostEnvironment _env;
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        private static readonly string[] _apiKeys = { "trilogy", "b7da8d63" };

        public QuanLyPhimController(SoaGatewayClient gateway, IWebHostEnvironment env)
        {
            _gateway = gateway;
            _env = env;
        }

        public async Task<IActionResult> Index(string? search, string? trangThai)
        {
            IEnumerable<Phim> query = await _gateway.GetPhimsAsync(trangThai);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    p.TenPhim.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    (p.DaoDien != null && p.DaoDien.Contains(search, StringComparison.OrdinalIgnoreCase)));
            }

            var list = query.OrderByDescending(p => p.MaPhim).ToList();
            ViewBag.Search = search;
            ViewBag.TrangThai = trangThai;
            return View(list);
        }

        public async Task<IActionResult> Them()
        {
            ViewBag.TheLoais = (await _gateway.GetTheLoaisAsync()).OrderBy(t => t.TenTheLoai).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Them(Phim model, List<int>? theLoaiIds)
        {
            if (ModelState.IsValid)
            {
                model.Poster = await DownloadPosterIfExternalAsync(model.Poster, model.TenPhim);
                var res = await _gateway.ThemPhimAsync(model, theLoaiIds);
                if (res.Success)
                {
                    TempData["SuccessMessage"] = $"Thêm phim \"{model.TenPhim}\" vào hệ thống thành công!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Không thể thêm phim.");
            }

            ViewBag.TheLoais = (await _gateway.GetTheLoaisAsync()).OrderBy(t => t.TenTheLoai).ToList();
            return View(model);
        }

        public async Task<IActionResult> CapNhat(int id)
        {
            var phim = await _gateway.GetPhimByIdAsync(id);
            if (phim == null) return NotFound();

            ViewBag.TheLoais = (await _gateway.GetTheLoaisAsync()).OrderBy(t => t.TenTheLoai).ToList();
            ViewBag.SelectedTheLoais = phim.PhimTheLoais.Select(pt => pt.MaTheLoai).ToList();
            return View(phim);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhat(int id, Phim model, List<int>? theLoaiIds)
        {
            if (id != model.MaPhim) return NotFound();

            if (ModelState.IsValid)
            {
                model.Poster = await DownloadPosterIfExternalAsync(model.Poster, model.TenPhim);
                var res = await _gateway.CapNhatPhimAsync(id, model, theLoaiIds);
                if (res.Success)
                {
                    TempData["SuccessMessage"] = "Cập nhật thông tin phim thành công!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, res.ErrorMessage ?? "Không thể cập nhật phim.");
            }

            ViewBag.TheLoais = (await _gateway.GetTheLoaisAsync()).OrderBy(t => t.TenTheLoai).ToList();
            return View(model);
        }

        public async Task<IActionResult> ChiTiet(int id)
        {
            var phim = await _gateway.GetPhimByIdAsync(id);
            if (phim == null) return NotFound();
            return View(phim);
        }

        [HttpPost]
        public async Task<IActionResult> Xoa(int id)
        {
            var res = await _gateway.XoaPhimAsync(id);
            if (res.Success)
            {
                TempData["SuccessMessage"] = "Đã xóa phim thành công.";
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task<string?> DownloadPosterIfExternalAsync(string? posterUrl, string tenPhim)
        {
            if (string.IsNullOrWhiteSpace(posterUrl)) return posterUrl;

            var trimmed = posterUrl.Trim();
            if (trimmed.StartsWith("/Ảnh/", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.TrimStart('/');
            }

            if (!trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed;
            }

            try
            {
                var bytes = await _http.GetByteArrayAsync(trimmed);
                if (bytes.Length < 2048) return trimmed;

                var anhDir = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "..", "Ảnh"));
                Directory.CreateDirectory(anhDir);

                var slug = System.Text.RegularExpressions.Regex.Replace(tenPhim.ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
                if (string.IsNullOrEmpty(slug)) slug = "movie";
                if (slug.Length > 32) slug = slug[..32];

                var fileName = $"poster_imdb_{slug}_{DateTime.Now:yyyyMMddHHmmss}.jpg";
                await System.IO.File.WriteAllBytesAsync(Path.Combine(anhDir, fileName), bytes);
                return $"Ảnh/{fileName}";
            }
            catch
            {
                return trimmed;
            }
        }

        #region IMDb & OMDb API Endpoints

        [HttpGet]
        public async Task<IActionResult> TimKiemIMDb(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return Json(new { success = false, message = "Vui lòng nhập từ khóa tìm kiếm phim." });
            }

            query = query.Trim();

            // 1. Thử gọi OMDb API với các API Key
            foreach (var key in _apiKeys)
            {
                try
                {
                    var url = $"https://www.omdbapi.com/?apikey={key}&s={Uri.EscapeDataString(query)}&type=movie";
                    var jsonStr = await _http.GetStringAsync(url);
                    using var doc = System.Text.Json.JsonDocument.Parse(jsonStr);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("Response", out var respProp) && respProp.GetString() == "True")
                    {
                        var searchArray = root.GetProperty("Search");
                        var movies = new List<object>();

                        foreach (var item in searchArray.EnumerateArray())
                        {
                            var title = item.GetProperty("Title").GetString() ?? "";
                            var year = item.TryGetProperty("Year", out var yProp) ? yProp.GetString() : "";
                            var imdbId = item.GetProperty("imdbID").GetString() ?? "";
                            var poster = item.TryGetProperty("Poster", out var pProp) ? pProp.GetString() : "";
                            if (poster == "N/A") poster = "";

                            movies.Add(new { title, year, imdbId, poster });
                        }

                        if (movies.Any())
                        {
                            return Json(new { success = true, movies });
                        }
                    }
                }
                catch
                {
                    // Thử key tiếp theo
                }
            }

            // 2. Fallback: Thử IMDb Suggestion API
            try
            {
                var cleanQuery = System.Text.RegularExpressions.Regex.Replace(query.ToLower(), "[^a-z0-9]", "");
                if (!string.IsNullOrEmpty(cleanQuery))
                {
                    var firstChar = cleanQuery[0];
                    var suggestUrl = $"https://v3.sg.media-imdb.com/suggestion/{firstChar}/{Uri.EscapeDataString(cleanQuery)}.json";
                    var suggestJson = await _http.GetStringAsync(suggestUrl);
                    using var sDoc = System.Text.Json.JsonDocument.Parse(suggestJson);
                    if (sDoc.RootElement.TryGetProperty("d", out var dArray))
                    {
                        var movies = new List<object>();
                        foreach (var item in dArray.EnumerateArray())
                        {
                            var id = item.TryGetProperty("id", out var idProp) ? idProp.GetString() : "";
                            var title = item.TryGetProperty("l", out var lProp) ? lProp.GetString() : "";
                            var year = item.TryGetProperty("y", out var yProp) ? yProp.GetInt32().ToString() : "";
                            var poster = "";
                            if (item.TryGetProperty("i", out var iProp) && iProp.TryGetProperty("imageUrl", out var imgProp))
                            {
                                poster = imgProp.GetString() ?? "";
                            }

                            if (!string.IsNullOrEmpty(id) && id.StartsWith("tt") && !string.IsNullOrEmpty(title))
                            {
                                movies.Add(new { title, year, imdbId = id, poster });
                            }
                        }

                        if (movies.Any())
                        {
                            return Json(new { success = true, movies });
                        }
                    }
                }
            }
            catch
            {
                // Bỏ qua
            }

            return Json(new { success = false, message = $"Không tìm thấy bộ phim nào phù hợp với từ khóa \"{query}\" trên IMDb." });
        }

        [HttpGet]
        public async Task<IActionResult> ChiTietIMDb(string imdbId)
        {
            if (string.IsNullOrWhiteSpace(imdbId))
            {
                return Json(new { success = false, message = "Mã IMDb không hợp lệ." });
            }

            imdbId = imdbId.Trim();

            foreach (var key in _apiKeys)
            {
                try
                {
                    var url = $"https://www.omdbapi.com/?apikey={key}&i={Uri.EscapeDataString(imdbId)}&plot=full";
                    var jsonStr = await _http.GetStringAsync(url);
                    using var doc = System.Text.Json.JsonDocument.Parse(jsonStr);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("Response", out var respProp) && respProp.GetString() == "True")
                    {
                        var title = root.GetProperty("Title").GetString() ?? "";
                        var plot = root.TryGetProperty("Plot", out var plProp) && plProp.GetString() != "N/A" ? plProp.GetString() : "";
                        var director = root.TryGetProperty("Director", out var dProp) && dProp.GetString() != "N/A" ? dProp.GetString() : "";
                        var actors = root.TryGetProperty("Actors", out var aProp) && aProp.GetString() != "N/A" ? aProp.GetString() : "";
                        var country = root.TryGetProperty("Country", out var cProp) && cProp.GetString() != "N/A" ? cProp.GetString() : "Mỹ";
                        var poster = root.TryGetProperty("Poster", out var pProp) && pProp.GetString() != "N/A" ? pProp.GetString() : "";
                        var rating = root.TryGetProperty("imdbRating", out var rProp) && rProp.GetString() != "N/A" ? rProp.GetString() : "";
                        var year = root.TryGetProperty("Year", out var yrProp) && yrProp.GetString() != "N/A" ? yrProp.GetString() : "";

                        // Parse Runtime
                        int runtime = 120;
                        if (root.TryGetProperty("Runtime", out var rtProp))
                        {
                            var rtStr = rtProp.GetString() ?? "";
                            var match = System.Text.RegularExpressions.Regex.Match(rtStr, @"\d+");
                            if (match.Success && int.TryParse(match.Value, out var parsedRt))
                            {
                                runtime = parsedRt;
                            }
                        }

                        // Parse Released date
                        string releasedDate = "";
                        if (root.TryGetProperty("Released", out var relProp))
                        {
                            var relStr = relProp.GetString() ?? "";
                            if (DateTime.TryParse(relStr, out var parsedDate))
                            {
                                releasedDate = parsedDate.ToString("yyyy-MM-dd");
                            }
                        }

                        // Map Age Rating
                        string doTuoi = "T13";
                        if (root.TryGetProperty("Rated", out var ratedProp))
                        {
                            var rated = (ratedProp.GetString() ?? "").ToUpper();
                            if (rated == "G" || rated == "TV-Y" || rated == "TV-G") doTuoi = "P";
                            else if (rated == "PG" || rated == "TV-PG") doTuoi = "K";
                            else if (rated == "PG-13" || rated == "TV-14") doTuoi = "T13";
                            else if (rated == "R" || rated == "NC-17" || rated == "TV-MA") doTuoi = "T18";
                        }

                        // Map TheLoai
                        var matchedTheLoaiIds = new List<int>();
                        var allTheLoais = await _gateway.GetTheLoaisAsync();
                        if (root.TryGetProperty("Genre", out var genreProp))
                        {
                            var genreStr = (genreProp.GetString() ?? "").ToLower();
                            foreach (var tl in allTheLoais)
                            {
                                var tenTl = tl.TenTheLoai.ToLower();
                                if ((genreStr.Contains("action") && tenTl.Contains("hành động")) ||
                                    (genreStr.Contains("adventure") && tenTl.Contains("phiêu lưu")) ||
                                    (genreStr.Contains("animation") && tenTl.Contains("hoạt hình")) ||
                                    (genreStr.Contains("comedy") && tenTl.Contains("hài hước")) ||
                                    (genreStr.Contains("crime") && tenTl.Contains("tội phạm")) ||
                                    (genreStr.Contains("documentary") && tenTl.Contains("tài liệu")) ||
                                    (genreStr.Contains("drama") && tenTl.Contains("chính kịch")) ||
                                    (genreStr.Contains("family") && tenTl.Contains("gia đình")) ||
                                    (genreStr.Contains("fantasy") && tenTl.Contains("giả tưởng")) ||
                                    (genreStr.Contains("history") && tenTl.Contains("lịch sử")) ||
                                    (genreStr.Contains("horror") && tenTl.Contains("kinh dị")) ||
                                    (genreStr.Contains("music") && tenTl.Contains("âm nhạc")) ||
                                    (genreStr.Contains("mystery") && tenTl.Contains("bí ẩn")) ||
                                    (genreStr.Contains("romance") && tenTl.Contains("lãng mạn")) ||
                                    (genreStr.Contains("sci-fi") && tenTl.Contains("khoa học viễn tưởng")) ||
                                    (genreStr.Contains("sport") && tenTl.Contains("thể thao")) ||
                                    (genreStr.Contains("thriller") && tenTl.Contains("giật gân")) ||
                                    (genreStr.Contains("war") && tenTl.Contains("chiến tranh")) ||
                                    (genreStr.Contains("western") && tenTl.Contains("miền tây")))
                                {
                                    matchedTheLoaiIds.Add(tl.MaTheLoai);
                                }
                            }
                        }

                        var trailer = $"https://www.youtube.com/results?search_query={Uri.EscapeDataString(title + " official trailer")}";

                        return Json(new
                        {
                            success = true,
                            data = new
                            {
                                tenPhim = title,
                                moTa = plot,
                                daoDien = director,
                                dienVien = actors,
                                thoiLuong = runtime,
                                quocGia = country,
                                poster = poster,
                                doTuoi = doTuoi,
                                ngayKhoiChieu = releasedDate,
                                trailer = trailer,
                                theLoaiIds = matchedTheLoaiIds,
                                imdbRating = rating,
                                year = year
                            }
                        });
                    }
                }
                catch
                {
                    // Thử key tiếp theo
                }
            }

            return Json(new { success = false, message = "Không thể tải chi tiết bộ phim từ IMDb." });
        }

        #endregion
    }
}
