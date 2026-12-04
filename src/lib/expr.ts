/**
 * Client-side preview evaluator for EMUI enable_if / visible_if expressions.
 * Mirrors spec/EMUI_FORMAT.md §3 operator precedence:
 * () > ! > == != < <= > >= > && > ||
 */

type TokKind = 'id' | 'num' | 'str' | 'bool' | 'op' | 'lparen' | 'rparen' | 'eof';
interface Tok {
  kind: TokKind;
  val: string;
}

function tokenize(src: string): Tok[] {
  const toks: Tok[] = [];
  let i = 0;
  while (i < src.length) {
    const ch = src[i];
    if (/\s/.test(ch)) {
      i++;
      continue;
    }
    if (ch === '(') {
      toks.push({ kind: 'lparen', val: '(' });
      i++;
      continue;
    }
    if (ch === ')') {
      toks.push({ kind: 'rparen', val: ')' });
      i++;
      continue;
    }
    const two = src.slice(i, i + 2);
    if (['==', '!=', '<=', '>=', '&&', '||'].includes(two)) {
      toks.push({ kind: 'op', val: two });
      i += 2;
      continue;
    }
    if (['!', '<', '>'].includes(ch)) {
      toks.push({ kind: 'op', val: ch });
      i++;
      continue;
    }
    if (ch === '"') {
      let s = '';
      i++;
      while (i < src.length && src[i] !== '"') {
        if (src[i] === '\\' && i + 1 < src.length) {
          i++;
          s += src[i];
        } else {
          s += src[i];
        }
        i++;
      }
      i++;
      toks.push({ kind: 'str', val: s });
      continue;
    }
    if (/[0-9]/.test(ch) || (ch === '-' && /[0-9]/.test(src[i + 1] ?? ''))) {
      let n = ch;
      i++;
      while (i < src.length && /[0-9.]/.test(src[i])) {
        n += src[i++];
      }
      toks.push({ kind: 'num', val: n });
      continue;
    }
    if (/[a-zA-Z_]/.test(ch)) {
      let id = ch;
      i++;
      while (i < src.length && /[a-zA-Z0-9_]/.test(src[i])) {
        id += src[i++];
      }
      if (id === 'true' || id === 'false') {
        toks.push({ kind: 'bool', val: id });
      } else {
        toks.push({ kind: 'id', val: id });
      }
      continue;
    }
    throw new Error(`Unexpected char '${ch}'`);
  }
  toks.push({ kind: 'eof', val: '' });
  return toks;
}

export function evalCondition(
  expr: unknown,
  values: Record<string, boolean | number | string>
): boolean {
  if (typeof expr !== 'string' || expr.trim().length === 0) return true;
  try {
    const toks = tokenize(expr);
    let pos = 0;
    const peek = () => toks[pos];
    const next = () => toks[pos++];

    function parseOr(): unknown {
      let left = parseAnd();
      while (peek().kind === 'op' && peek().val === '||') {
        next();
        const right = parseAnd();
        left = Boolean(left) || Boolean(right);
      }
      return left;
    }

    function parseAnd(): unknown {
      let left = parseCmp();
      while (peek().kind === 'op' && peek().val === '&&') {
        next();
        const right = parseCmp();
        left = Boolean(left) && Boolean(right);
      }
      return left;
    }

    function parseCmp(): unknown {
      let left = parseUnary();
      while (
        peek().kind === 'op' &&
        ['==', '!=', '<', '<=', '>', '>='].includes(peek().val)
      ) {
        const op = next().val;
        const right = parseUnary();
        switch (op) {
          case '==':
            left = left === right;
            break;
          case '!=':
            left = left !== right;
            break;
          case '<':
            left = Number(left) < Number(right);
            break;
          case '<=':
            left = Number(left) <= Number(right);
            break;
          case '>':
            left = Number(left) > Number(right);
            break;
          case '>=':
            left = Number(left) >= Number(right);
            break;
        }
      }
      return left;
    }

    function parseUnary(): unknown {
      if (peek().kind === 'op' && peek().val === '!') {
        next();
        return !Boolean(parseUnary());
      }
      return parsePrimary();
    }

    function parsePrimary(): unknown {
      const t = next();
      if (t.kind === 'lparen') {
        const v = parseOr();
        if (peek().kind === 'rparen') next();
        return v;
      }
      if (t.kind === 'bool') return t.val === 'true';
      if (t.kind === 'num') return Number(t.val);
      if (t.kind === 'str') return t.val;
      if (t.kind === 'id') return values[t.val] ?? false;
      return true;
    }

    return Boolean(parseOr());
  } catch {
    return true;
  }
}
