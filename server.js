const http = require("http");
const fs = require("fs");
const path = require("path");

const PORT = 3000;
const ROOT = __dirname;

const MIME_TYPES = {
  ".html": "text/html; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".js": "application/javascript; charset=utf-8",
  ".json": "application/json; charset=utf-8",
  ".png": "image/png",
  ".jpg": "image/jpeg",
  ".jpeg": "image/jpeg",
  ".webp": "image/webp",
  ".gif": "image/gif",
  ".svg": "image/svg+xml",
  ".ico": "image/x-icon",
  ".woff": "font/woff",
  ".woff2": "font/woff2",
  ".ttf": "font/ttf",
  ".pdf": "application/pdf"
};

const BACKEND_WWWROOT = path.join(ROOT, "backend", "src", "TroSinhVien.WebApi", "wwwroot");

const server = http.createServer((req, res) => {
  // Parse URL an toàn, tách pathname và search query
  const parsedUrl = new URL(req.url, `http://${req.headers.host || "localhost"}`);
  let pathname = decodeURIComponent(parsedUrl.pathname);

  // Mặc định trang chủ
  if (pathname === "/" || pathname === "") {
    pathname = "/index.html";
  }

  // 0. Hỗ trợ phục vụ tệp tải lên (/uploads/...) từ backend wwwroot nếu có
  if (pathname.startsWith("/uploads/")) {
    const backendUploadFile = path.join(BACKEND_WWWROOT, pathname);
    if (fs.existsSync(backendUploadFile) && fs.statSync(backendUploadFile).isFile()) {
      return sendFile(backendUploadFile, res);
    }
  }

  let filePath = path.join(ROOT, pathname);

  // 1. Nếu đường dẫn trỏ tới file tồn tại trực tiếp
  if (fs.existsSync(filePath) && fs.statSync(filePath).isFile()) {
    return sendFile(filePath, res);
  }

  // 2. Nếu đường dẫn không có đuôi .html (ví dụ /room-detail hoặc /landlord-rooms)
  if (!path.extname(pathname)) {
    const htmlPath = path.join(ROOT, pathname + ".html");
    if (fs.existsSync(htmlPath) && fs.statSync(htmlPath).isFile()) {
      return sendFile(htmlPath, res);
    }
  }

  // 3. Fallback kiểm tra index.html trong thư mục con
  if (fs.existsSync(filePath) && fs.statSync(filePath).isDirectory()) {
    const subIndex = path.join(filePath, "index.html");
    if (fs.existsSync(subIndex)) {
      return sendFile(subIndex, res);
    }
  }

  // 4. Trả về 404 nếu không tìm thấy
  const notFoundPath = path.join(ROOT, "404.html");
  if (fs.existsSync(notFoundPath)) {
    res.writeHead(404, { "Content-Type": "text/html; charset=utf-8" });
    return fs.createReadStream(notFoundPath).pipe(res);
  } else {
    res.writeHead(404, { "Content-Type": "text/plain; charset=utf-8" });
    return res.end("404 Not Found");
  }
});

function sendFile(targetPath, res) {
  const ext = path.extname(targetPath).toLowerCase();
  const mime = MIME_TYPES[ext] || "application/octet-stream";
  const headers = {
    "Content-Type": mime,
    "Cache-Control": "no-cache, no-store, must-revalidate"
  };
  if (ext === ".pdf") {
    headers["Content-Disposition"] = "inline";
  }
  res.writeHead(200, headers);
  fs.createReadStream(targetPath).pipe(res);
}

server.listen(PORT, () => {
  console.log(`Frontend Web Server is listening on http://localhost:${PORT}`);
});
