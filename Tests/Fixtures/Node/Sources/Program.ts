import {createServer} from "node:http";

const server = createServer((request, response) => {
	response.statusCode = 200;
	response.setHeader("Content-Type", "text/plain");
	response.end("Hello, World!");
});

server.listen(3_000, "127.0.0.1", () =>
	console.log("Server running at http://127.0.0.1:3000/"));
