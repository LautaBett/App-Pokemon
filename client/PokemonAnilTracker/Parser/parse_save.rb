require "json"

def Object.const_missing(name)
  klass = Class.new
  const_set(name, klass)
  klass
end

def define_placeholder_class(full_name)
  return if full_name.nil? || full_name.empty?
  return unless full_name.match?(/\A[A-Z][A-Za-z0-9_]*(::[A-Z][A-Za-z0-9_]*)*\z/)

  parts = full_name.split("::")
  namespace = Object

  parts.each_with_index do |part, index|
    if namespace.const_defined?(part, false)
      namespace = namespace.const_get(part)
      next
    end

    value = index == parts.length - 1 ? Class.new : Module.new
    namespace.const_set(part, value)
    namespace = value
  end
rescue NameError, TypeError
  nil
end

def preload_placeholder_classes(raw)
  raw.scan(/[A-Z][A-Za-z0-9_]*(?:::[A-Z][A-Za-z0-9_]*)*/).uniq.each do |name|
    define_placeholder_class(name)
  end
end

def normalize(value, depth = 0)
  return nil if depth > 24

  case value
  when NilClass, TrueClass, FalseClass, Numeric, String
    value
  when Symbol
    value.to_s
  when Array
    value.map { |item| normalize(item, depth + 1) }
  when Hash
    value.each_with_object({}) do |(key, val), output|
      output[key.to_s] = normalize(val, depth + 1)
    end
  else
    data = {}
    value.instance_variables.each do |ivar|
      data[ivar.to_s.delete("@")] = normalize(value.instance_variable_get(ivar), depth + 1)
    end

    {
      "__class" => value.class.name,
      "data" => data
    }
  end
end

def walk(node, &block)
  yield node

  case node
  when Array
    node.each { |item| walk(item, &block) }
  when Hash
    node.each_value { |value| walk(value, &block) }
  end
end

def find_first_class(root, class_name)
  found = nil
  walk(root) do |node|
    next unless node.is_a?(Hash)
    next unless node["__class"] == class_name

    found = node
    break
  end
  found
end

def number_from(obj, *keys)
  return 0 unless obj.is_a?(Hash)

  data = obj["data"] || obj
  keys.each do |key|
    value = data[key.to_s]
    return value.to_i if value.is_a?(Numeric) || value.to_s.match?(/\A\d+\z/)
  end
  0
end

def string_from(obj, *keys)
  return "" unless obj.is_a?(Hash)

  data = obj["data"] || obj
  keys.each do |key|
    value = data[key.to_s]
    return value.to_s unless value.nil? || value.to_s.empty?
  end
  ""
end

def truthy_count(value)
  case value
  when Array
    value.count { |item| truthy_value?(item) }
  when Hash
    value.values.count { |item| truthy_value?(item) }
  else
    value.to_i
  end
end

def truthy_value?(value)
  return true if value == true
  return false if value.nil? || value == false

  value.to_i > 0
rescue NoMethodError
  false
end

def extract_party(trainer)
  data = trainer && trainer["data"] || {}
  party = data["party"] || data["pokemonParty"] || []
  return [] unless party.is_a?(Array)

  party.first(6).map do |pokemon|
    pdata = pokemon.is_a?(Hash) ? (pokemon["data"] || pokemon) : {}
    species = pdata["speciesName"] || pdata["name"] || pdata["species"] || pdata["personalID"] || "???"
    level = pdata["level"] || pdata["totalhp"] || 0
    gender = pdata["gender"] || ""
    shiny = pdata["shiny"] == true || pdata["shinyflag"] == true

    {
      "species" => species.to_s,
      "level" => level.to_i,
      "gender" => gender.to_s,
      "shiny" => shiny
    }
  end
end

def extract_progress(root)
  trainer = find_first_class(root, "PokeBattle_Trainer")
  global = find_first_class(root, "PokemonGlobalMetadata")
  system = find_first_class(root, "PokemonSystem")

  trainer_data = trainer && trainer["data"] || {}
  global_data = global && global["data"] || {}

  badges_source = trainer_data["badges"] || trainer_data["badge_count"] || []
  seen_source = trainer_data["seen"] || trainer_data["pokedexSeen"] || []
  owned_source = trainer_data["owned"] || trainer_data["pokedexOwned"] || []

  notes = []
  notes << "Parser generico: ajustar mapeo luego de inspeccionar la estructura real de Pokemon Anil."
  notes << "Trainer detectado: #{!trainer.nil?}"
  notes << "PokemonGlobalMetadata detectado: #{!global.nil?}"
  notes << "PokemonSystem detectado: #{!system.nil?}"

  map_name = string_from(global_data, "mapName", "map_name", "map")

  {
    "version" => "pokemon-anil",
    "playTimeSeconds" => number_from(global, "playTime", "play_time", "frames") / 40,
    "badges" => truthy_count(badges_source),
    "pokedexSeen" => truthy_count(seen_source),
    "pokedexOwned" => truthy_count(owned_source),
    "mapName" => map_name.empty? ? "Desconocido" : map_name,
    "money" => number_from(trainer, "money"),
    "party" => extract_party(trainer),
    "extractedNotes" => notes
  }
end

save_path = ARGV[0]
if save_path.nil? || save_path.empty?
  warn "Usage: ruby parse_save.rb path/to/Game.rxdata [--dump]"
  exit 2
end

raw = File.binread(save_path)
preload_placeholder_classes(raw)
loaded = Marshal.load(raw)
root = normalize(loaded)

if ARGV.include?("--dump")
  puts JSON.pretty_generate(root)
else
  puts JSON.generate(extract_progress(root))
end
