# doc_ingestor.py
import sys
import json
import fitz  # PyMuPDF
from docx import Document
from transformers import AutoTokenizer

tokenizer = AutoTokenizer.from_pretrained("sentence-transformers/all-MiniLM-L6-v2")
MAX_TOKENS = 480

def count_tokens(text):
    return len(tokenizer.encode(text, add_special_tokens=False))

def split_text_by_tokens(text, max_tokens):
    lines = [line.strip() for line in text.split("\n") if line.strip()]
    chunks = []
    current = ""
    current_tokens = 0

    for line in lines:
        line_tokens = count_tokens(line)
        if current_tokens + line_tokens > max_tokens:
            if current:
                chunks.append(current.strip())
                current = ""
                current_tokens = 0
        current += line + "\n"
        current_tokens += line_tokens

    if current.strip():
        chunks.append(current.strip())

    return chunks

def process_docx(file_path):
    doc = Document(file_path)
    text_blocks = [para.text for para in doc.paragraphs if para.text.strip()]
    return text_blocks

def process_pdf(file_path):
    doc = fitz.open(file_path)
    blocks = []
    for page in doc:
        text = page.get_text().strip()
        if text:
            blocks.extend([line for line in text.split("\n\n") if line.strip()])
    return blocks

def main():
    if len(sys.argv) != 2:
        print("Usage: python doc_ingestor.py <file.docx|file.pdf>")
        sys.exit(1)

    file_path = sys.argv[1]
    if file_path.lower().endswith(".docx"):
        blocks = process_docx(file_path)
        file_type = "docx"
    elif file_path.lower().endswith(".pdf"):
        blocks = process_pdf(file_path)
        file_type = "pdf"
    else:
        print("Unsupported file type")
        sys.exit(1)

    output = []
    for i, block in enumerate(blocks):
        splits = split_text_by_tokens(block, MAX_TOKENS)
        for j, chunk in enumerate(splits):
            output.append({
                "type": file_type,
                "chunk_index": j,
                "text": chunk,
                "token_count": count_tokens(chunk),
                "split_count": len(splits)
            })

    print(json.dumps(output, indent=2))

if __name__ == "__main__":
    main()
