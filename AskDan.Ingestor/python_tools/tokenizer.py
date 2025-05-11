import sys
import json
from transformers import AutoTokenizer

tokenizer = AutoTokenizer.from_pretrained("sentence-transformers/all-MiniLM-L6-v2")

def count_tokens(text):
    return len(tokenizer.encode(text, add_special_tokens=False))

if __name__ == "__main__":
    try:
        input_text = sys.stdin.read()
        token_count = count_tokens(input_text)
        print(json.dumps({"tokens": token_count}))
    except Exception as e:
        print(f"ERROR: {e}", file=sys.stderr)
        sys.exit(1)