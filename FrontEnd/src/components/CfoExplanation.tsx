type CfoExplanationProps = {
  text: string;
};

export function CfoExplanation({ text }: CfoExplanationProps) {
  const paragraphs = text
    .replaceAll("**", "")
    .split(/\n+/)
    .map((item) => item.trim())
    .filter(Boolean);

  if (paragraphs.length === 0) {
    return <p>No explanation has been generated yet.</p>;
  }

  return (
    <div className="explanation-copy">
      {paragraphs.map((paragraph) => (
        <p key={paragraph}>{paragraph}</p>
      ))}
    </div>
  );
}
